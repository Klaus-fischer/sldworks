// <copyright file="ICustomSwAddin.cs" company="SIM Automation">
// Copyright (c) SIM Automation. All rights reserved.
// </copyright>

namespace SIM.SldWorks.Abstractions;

/// <summary>
/// Addin declaration that is used to implement a custom SolidWorks addin.
/// This addin will be loaded by the bootloader in this project.
/// </summary>
public interface ICustomSwAddin
{
    /// <summary>
    /// Gets the Name of the addin.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Connects the addin to SolidWorks.
    /// This method is called by the bootloader when the addin is loaded.
    /// </summary>
    /// <param name="swApp">The SolidWorks application object.</param>
    /// <param name="cookie">The cookie for the addin.</param>
    /// <param name="baseCommandId">The base command ID.</param>
    /// <param name="groupId">The group ID.</param>
    void OnConnect(object swApp, int cookie, int baseCommandId, int groupId);

    /// <summary>
    /// Disconnects the addin from SolidWorks.
    /// This method is called by the bootloader when the addin is unloaded.
    /// </summary>
    void OnDisconnect();

    /// <summary>
    /// Executes a command with the given command ID. 
    /// This method is called by the bootloader when a command is executed.
    /// </summary>
    /// <param name="commandId">The Id of the command to execute.</param>
    void ExecuteCommand(int commandId);

    /// <summary>
    /// Checks if an command can be executed.
    /// </summary>
    /// <param name="commandId">The Id of the command to check.</param>
    /// <returns>The <see cref="CommandState"/> indicating the execution state.</returns>
    CommandState CanExecuteCommand(int commandId);
}
