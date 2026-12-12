// <copyright file="SwBootloader.cs" company="SIM Automation">
// Copyright (c) SIM Automation. All rights reserved.
// </copyright>

namespace SIM.SldWorks.Bootloader;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Win32;
using SIM.SldWorks.Abstractions;
using SolidWorks.Interop.swpublished;

[Guid("999B54F2-71D1-46E5-A37B-E855FDC69F14")]
[ComVisible(true)]
public class SwBootloader : ISwAddin
{
    private readonly Dictionary<int, (PluginLoadContext Context, ICustomSwAddin Addin)> addins = new();

    public bool ConnectToSW(object swApp, int cookie)
    {
        var baseDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!;
        var configPath = Path.Combine(baseDir, "config.json");

        if (!File.Exists(configPath))
        {
            return false;
        }

        var config = JsonSerializer.Deserialize<BootloaderConfig>(File.ReadAllText(configPath));
        if (config?.Plugins == null)
        {
            return false;
        }

        int slotIndex = 1;

        foreach (var pluginPath in config.Plugins)
        {
            if (!File.Exists(pluginPath))
            {
                continue;
            }

            try
            {
                var context = new PluginLoadContext(pluginPath);
                var assembly = context.LoadFromAssemblyPath(pluginPath);

                var addinTypes = assembly.GetTypes()
                    .Where(t => typeof(ICustomSwAddin).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract);

                foreach (var type in addinTypes)
                {
                    if (Activator.CreateInstance(type) is ICustomSwAddin addin)
                    {
                        int baseCommandId = slotIndex * 1000;
                        addin.OnConnect(swApp, cookie, baseCommandId, slotIndex);

                        this.addins[slotIndex] = (context, addin);
                        slotIndex++;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Bootloader Fehler bei {pluginPath}: {ex.Message}");
            }
        }

        return true;
    }

    public bool DisconnectFromSW()
    {
        foreach (var (context, addin) in this.addins.Values)
        {
            try
            {
                addin.OnDisconnect();
            }
            catch
            {
            }

            context.Unload();
        }

        this.addins.Clear();
        return true;
    }

    public void OnCommandCallback(string idStr)
    {
        if (int.TryParse(idStr, out int id) && this.addins.TryGetValue(id / 1000, out var entry))
        {
            entry.Addin.ExecuteCommand(id);
        }
    }

    public int OnCommandEnable(string idStr)
    {
        if (int.TryParse(idStr, out int id) && this.addins.TryGetValue(id / 1000, out var entry))
        {
            return (int)entry.Addin.CanExecuteCommand(id);
        }

        return 0;
    }

    [ComRegisterFunction]
    public static void RegisterFunction(Type t)
    {
        try
        {
            string keyPath = $@"SOFTWARE\SolidWorks\Addins\{{{t.GUID}}}";
            using var rk = Registry.LocalMachine.CreateSubKey(keyPath);
            rk.SetValue(null, 0);
            rk.SetValue("Description", "SIM SOLIDWORKS .NET 8 Plugin Bootloader");
            rk.SetValue("Title", "SIM Plugin Bootloader");

            string startupPath = $@"Software\SolidWorks\AddInsStartup\{{{t.GUID}}}";
            using var rkStart = Registry.CurrentUser.CreateSubKey(startupPath);
            rkStart.SetValue(null, 1, RegistryValueKind.DWord);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"COM Register Fehler: {ex.Message}");
        }
    }

    [ComUnregisterFunction]
    public static void UnregisterFunction(Type t)
    {
        try
        {
            Registry.LocalMachine.DeleteSubKey($@"SOFTWARE\SolidWorks\Addins\{{{t.GUID}}}", false);
            Registry.CurrentUser.DeleteSubKey($@"Software\SolidWorks\AddInsStartup\{{{t.GUID}}}", false);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"COM Unregister Fehler: {ex.Message}");
        }
    }
}
