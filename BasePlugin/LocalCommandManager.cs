// <copyright file="LocalCommandManager.cs" company="SIM Automation">
// Copyright (c) SIM Automation. All rights reserved.
// </copyright>
namespace SIM.SldWorks.BasePlugin;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using SIM.SldWorks.Abstractions;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

public class LocalCommandManager : IDisposable
{
    private readonly ISldWorks swApp;
    private readonly ICommandManager cmdMgr;
    private readonly int cookie;
    private readonly int baseCommandId;
    private readonly int groupId;

    private int nextId;
    private string[]? iconStripPaths;

    private readonly Dictionary<int, ISwCommand> commands = new();
    private readonly List<(int Id, string TabName, ISwCommand Command)> ribbonButtons = new();
    private readonly List<(int Id, swDocumentTypes_e DocType, swSelectType_e SelectType, ISwCommand Command)> contextMenus = new();

    public LocalCommandManager(ISldWorks swApp, int cookie, int baseCommandId, int groupId)
    {
        this.swApp = swApp;
        this.cookie = cookie;
        this.baseCommandId = baseCommandId;
        this.groupId = groupId;
        this.nextId = baseCommandId;
        this.cmdMgr = this.swApp.GetCommandManager(cookie);
    }

    public void SetIconStrips(params string[] relativePaths)
    {
        string pluginDir = Path.GetDirectoryName(this.GetType().Assembly.Location) ?? string.Empty;
        var callingAssembly = Assembly.GetCallingAssembly();
        if (callingAssembly != null && !string.IsNullOrEmpty(callingAssembly.Location))
        {
            pluginDir = Path.GetDirectoryName(callingAssembly.Location)!;
        }

        this.iconStripPaths = relativePaths
            .Select(p => Path.IsPathRooted(p) ? p : Path.Combine(pluginDir, p))
            .ToArray();
    }

    private int RegisterCommand(ISwCommand command)
    {
        if (this.nextId >= this.baseCommandId + 1000)
        {
            throw new InvalidOperationException("Maximale Anzahl von 1000 Commands pro Add-in überschritten.");
        }

        int id = this.nextId++;
        this.commands[id] = command;
        return id;
    }

    public int AddRibbonButton(string tabName, ISwCommand command)
    {
        int id = this.RegisterCommand(command);
        this.ribbonButtons.Add((id, tabName, command));
        return id;
    }

    public int AddContextMenu(swDocumentTypes_e docType, swSelectType_e selectType, ISwCommand command)
    {
        int id = this.RegisterCommand(command);
        this.contextMenus.Add((id, docType, selectType, command));
        return id;
    }

    internal void BuildUi()
    {
        int subGroupOffset = 0;
        foreach (var tabGroup in this.ribbonButtons.GroupBy(b => b.TabName))
        {
            int errors = 0;
            int uniqueGroupId = (this.groupId * 100) + subGroupOffset++;

            var cmdGroup = this.cmdMgr.CreateCommandGroup2(uniqueGroupId, tabGroup.Key, tabGroup.Key, "", -1, true, ref errors);

            if (this.iconStripPaths != null && this.iconStripPaths.Length > 0)
            {
                cmdGroup.IconList = this.iconStripPaths;
                cmdGroup.MainIconList = this.iconStripPaths;
            }

            var cmdIds = new List<int>();
            var textTypes = new List<int>();

            foreach (var btn in tabGroup)
            {
                int itemIndex = cmdGroup.AddCommandItem2(
                    btn.Command.Title,
                    -1,
                    btn.Command.Tooltip,
                    btn.Command.Title,
                    btn.Command.ImageIndex,
                    $"OnCommandCallback({btn.Id})",
                    $"OnCommandEnable({btn.Id})",
                    btn.Id,
                    (int)(swCommandItemType_e.swMenuItem | swCommandItemType_e.swToolbarItem));

                cmdIds.Add(itemIndex);
                textTypes.Add((int)swCommandTabButtonTextDisplay_e.swCommandTabButton_TextBelow);
            }

            cmdGroup.HasToolbar = true;
            cmdGroup.HasMenu = true;
            cmdGroup.Activate();

            int[] docTypes =
            {
                (int)swDocumentTypes_e.swDocPART,
                (int)swDocumentTypes_e.swDocASSEMBLY,
                (int)swDocumentTypes_e.swDocDRAWING,
            };

            foreach (int docType in docTypes)
            {
                var tab = this.cmdMgr.GetCommandTab(docType, tabGroup.Key) ?? this.cmdMgr.AddCommandTab(docType, tabGroup.Key);
                var tabBox = tab.AddCommandTabBox();
                int[] swCmdIds = cmdIds.Select(idx => cmdGroup.CommandID[idx]).ToArray();
                tabBox.AddCommands(swCmdIds, textTypes.ToArray());
            }
        }

        foreach (var ctx in this.contextMenus)
        {
            this.swApp.AddMenuPopupItem4(
                (int)ctx.DocType,
                this.cookie,
                ctx.SelectType.ToString(),
                ctx.Command.Title,
                $"OnCommandCallback({ctx.Id})",
                $"OnCommandEnable({ctx.Id})",
                ctx.Command.Tooltip,
                "");
        }
    }

    internal void Execute(int commandId)
    {
        if (this.commands.TryGetValue(commandId, out var command))
        {
            command.Execute();
        }
    }

    internal CommandState CanExecute(int commandId)
    {
        if (!this.commands.TryGetValue(commandId, out var command))
        {
            return CommandState.Disabled;
        }

        bool isEnabled = command.IsEnabled();
        bool isChecked = command is ICheckableCommand checkable && checkable.IsChecked;

        return (isEnabled, isChecked) switch
        {
            (false, false) => CommandState.Disabled,
            (true,  false) => CommandState.Enabled,
            (false, true)  => CommandState.Checked,
            (true,  true)  => CommandState.EnabledAndChecked,
        };
    }

    public void Dispose()
    {
        for (int i = 0; i < 10; i++)
        {
            this.cmdMgr.RemoveCommandGroup2((this.groupId * 100) + i, false);
        }

        foreach (var ctx in this.contextMenus)
        {
            this.swApp.RemoveMenuPopupItem2(
                (int)ctx.DocType,
                this.cookie,
                (int)ctx.SelectType,
                ctx.Command.Title,
                $"OnCommandCallback({ctx.Id})",
                $"OnCommandEnable({ctx.Id})",
                ctx.Command.Tooltip,
                "");
        }
    }
}
