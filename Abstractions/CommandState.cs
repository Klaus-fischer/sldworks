// <copyright file="CommandState.cs" company="SIM Automation">
// Copyright (c) SIM Automation. All rights reserved.
// </copyright>

namespace SIM.SldWorks.Abstractions;

using System;

/// <summary>
/// The <see cref="CommandState"/> enumeration defines the possible states of a command.
/// </summary>
[Flags]
public enum CommandState
{
    /// <summary>
    /// Command is disabled.
    /// </summary>
    Disabled = 0,

    /// <summary>
    /// Command is enabled.
    /// </summary>
    Enabled = 1,

    /// <summary>
    /// CommandButton is checked, but disabled.
    /// </summary>
    Checked = 2,

    /// <summary>
    /// CommandButton is checked and enabled.
    /// </summary>
    EnabledAndChecked = Enabled | Checked,
}
