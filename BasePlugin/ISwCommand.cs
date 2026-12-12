// <copyright file="ISwCommand.cs" company="SIM Automation">
// Copyright (c) SIM Automation. All rights reserved.
// </copyright>

namespace SIM.SldWorks.BasePlugin
{
    public interface ISwCommand
    {
        string Title { get; }

        string Tooltip { get; }

        int ImageIndex { get; }

        bool IsEnabled();

        void Execute();
    }

    public interface ICheckableCommand : ISwCommand
    {
        bool IsChecked { get; }
    }

    public abstract class SwCommandBase : ISwCommand
    {
        public abstract string Title { get; }

        public virtual string Tooltip => this.Title;

        public virtual int ImageIndex => 0;

        public virtual bool IsEnabled() => true;

        public abstract void Execute();
    }
}
