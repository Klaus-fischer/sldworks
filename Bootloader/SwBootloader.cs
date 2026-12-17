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

#if NET8_0
[Guid("999B54F2-71D1-46E5-A37B-E855FDC69F14")]
#else
[Guid("A4D612EF-B1F9-4281-AA36-73B9E6FB77F8")]
#endif
[ComVisible(true)]
public class SwBootloader : ISwAddin
{
#if NET8_0
    private readonly Dictionary<int, (PluginLoadContext Context, ICustomSwAddin Addin)> addins = new();
#else
    private readonly Dictionary<int, ICustomSwAddin> addins = new();

#endif

    /// <inheritdoc/>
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

        var slotIndex = 1;

        foreach (var pluginPath in config.Plugins)
        {
            if (!File.Exists(pluginPath))
            {
                continue;
            }

            try
            {
#if NET8_0
                var context = new PluginLoadContext(pluginPath);
                var assembly = context.LoadFromAssemblyPath(pluginPath);
#else
                var assembly = Assembly.LoadFrom(pluginPath);
#endif

                var addinTypes = assembly.GetTypes()
                    .Where(t => typeof(ICustomSwAddin).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract);

                foreach (var type in addinTypes)
                {
                    if (Activator.CreateInstance(type) is ICustomSwAddin addin)
                    {
                        int baseCommandId = slotIndex * 1000;
                        addin.OnConnect(swApp, cookie, baseCommandId, slotIndex);

#if NET8_0
                        this.addins[slotIndex] = (context, addin);
#else
                        this.addins[slotIndex] = addin;
#endif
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
#if NET8_0
        foreach (var (context, addin) in this.addins.Values)
#else
        foreach (var addin in this.addins.Values)
#endif
        {
            try
            {
                addin.OnDisconnect();
            }
            catch
            {
            }

#if NET8_0
            context.Unload();
#endif
        }

        this.addins.Clear();
        return true;
    }

    public void OnCommandCallback(string idStr)
    {
        if (int.TryParse(idStr, out int id) && this.addins.TryGetValue(id / 1000, out var entry))
        {
#if NET8_0
            entry.Addin.ExecuteCommand(id);
#else
            entry.ExecuteCommand(id);
#endif
        }
    }

    public int OnCommandEnable(string idStr)
    {
        if (int.TryParse(idStr, out int id) && this.addins.TryGetValue(id / 1000, out var entry))
        {
#if NET8_0
            return (int)entry.Addin.CanExecuteCommand(id);
#else
            return (int)entry.CanExecuteCommand(id);
#endif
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
#if NET8_0
            rk.SetValue("Description", "SIM SOLIDWORKS .NET 8 Plugin Bootloader");
#else
            rk.SetValue("Description", "SIM SOLIDWORKS .NET-Framework 48 Plugin Bootloader");
#endif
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
