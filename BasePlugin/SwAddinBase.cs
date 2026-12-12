// <copyright file="SwAddinBase.cs" company="SIM Automation">
// Copyright (c) SIM Automation. All rights reserved.
// </copyright>

namespace SIM.SldWorks.BasePlugin;

using SIM.SldWorks.Abstractions;
using SolidWorks.Interop.sldworks;

public abstract class SwAddinBase : ICustomSwAddin
{
    /// <inheritdoc/>
    public abstract string Name { get; }

    protected SolidWorksApplication Application { get; private set; } = null!;

    protected LocalCommandManager Commands { get; private set; } = null!;

    /// <inheritdoc/>
    public void OnConnect(object swApp, int cookie, int baseCommandId, int groupId)
    {
        if (swApp is not ISldWorks sldWorks)
        {
            return;
        }

        this.Application = new SolidWorksApplication(sldWorks);
        this.Commands = new LocalCommandManager(sldWorks, cookie, baseCommandId, groupId);

        this.OnStartup();
        this.Commands.BuildUi();
    }

    /// <inheritdoc/>
    public void OnDisconnect()
    {
        this.OnShutdown();
        this.Commands?.Dispose();
        this.Application?.Dispose();
    }

    /// <inheritdoc/>
    public void ExecuteCommand(int commandId) => this.Commands.Execute(commandId);

    /// <inheritdoc/>
    public CommandState CanExecuteCommand(int commandId) => this.Commands.CanExecute(commandId);

    protected abstract void OnStartup();

    protected abstract void OnShutdown();
}
