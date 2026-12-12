// <copyright file="Model.cs" company="SIM Automation">
// Copyright (c) SIM Automation. All rights reserved.
// </copyright>

namespace SIM.SldWorks.BasePlugin;

using System;
using SolidWorks.Interop.sldworks;

public abstract class Model : IDisposable
{
    private ModelPropertyHandler? modelPropertyHandler;

    public event ModelDestroyedHandler? OnDestroyed;

    public IModelDoc2 UnsafeObject { get; private set; }

    public IntPtr ComPointer { get; }

    public string FilePath { get; private set; }

    internal Model(IModelDoc2 rawModel, IntPtr comPointer)
    {
        this.UnsafeObject = rawModel ?? throw new ArgumentNullException(nameof(rawModel));
        this.ComPointer = comPointer;
        this.FilePath = this.UnsafeObject.GetPathName() ?? string.Empty;

        this.RegisterDestroyEvent();
    }

    internal void RefreshFilePath()
    {
        this.FilePath = this.UnsafeObject.GetPathName() ?? string.Empty;
    }

    protected abstract void RegisterDestroyEvent();

    protected abstract void UnregisterDestroyEvent();

    protected int OnNativeDestroy(int destroyType)
    {
        this.UnregisterDestroyEvent();
        this.OnDestroyed?.Invoke(this, destroyType);
        return 0;
    }

    public IPropertyHandler Properties => this.modelPropertyHandler
        ??= new ModelPropertyHandler(() => this.UnsafeObject, string.Empty);

    public IPropertyHandler GetPropertyHandler(string configurationName)
    {
        return new ModelPropertyHandler(() => this.UnsafeObject, configurationName);
    }

    public void Dispose()
    {
        this.UnregisterDestroyEvent();
        this.UnsafeObject = null!;
    }
}

internal class VoidModel : Model
{
    internal VoidModel(IModelDoc2 rawModel, IntPtr comPointer)
        : base(rawModel, comPointer)
    {
    }

    protected override void RegisterDestroyEvent()
    {
    }

    protected override void UnregisterDestroyEvent()
    {
    }
}

public class PartModel : Model
{
    public IPartDoc UnsavePart => (IPartDoc)this.UnsafeObject;

    internal PartModel(IModelDoc2 rawModel, IntPtr comPointer)
        : base(rawModel, comPointer)
    {
    }

    protected override void RegisterDestroyEvent()
    {
        if (this.UnsafeObject is PartDoc part)
        {
            part.DestroyNotify2 += this.OnNativeDestroy;
        }
    }

    protected override void UnregisterDestroyEvent()
    {
        if (this.UnsafeObject is PartDoc part)
        {
            part.DestroyNotify2 -= this.OnNativeDestroy;
        }
    }
}

public class AssemblyModel : Model
{
    public IAssemblyDoc UnsaveAssembly => (IAssemblyDoc)this.UnsafeObject;

    internal AssemblyModel(IModelDoc2 rawModel, IntPtr comPointer)
        : base(rawModel, comPointer)
    {
    }

    protected override void RegisterDestroyEvent()
    {
        if (this.UnsafeObject is AssemblyDoc assembly)
        {
            assembly.DestroyNotify2 += this.OnNativeDestroy;
        }
    }

    protected override void UnregisterDestroyEvent()
    {
        if (this.UnsafeObject is AssemblyDoc assembly)
        {
            assembly.DestroyNotify2 -= this.OnNativeDestroy;
        }
    }
}

public class DrawingModel : Model
{
    public IDrawingDoc UnsaveDrawing => (IDrawingDoc)this.UnsafeObject;

    internal DrawingModel(IModelDoc2 rawModel, IntPtr comPointer)
        : base(rawModel, comPointer)
    {
    }

    protected override void RegisterDestroyEvent()
    {
        if (this.UnsafeObject is DrawingDoc drawing)
        {
            drawing.DestroyNotify2 += this.OnNativeDestroy;
        }
    }

    protected override void UnregisterDestroyEvent()
    {
        if (this.UnsafeObject is DrawingDoc drawing)
        {
            drawing.DestroyNotify2 -= this.OnNativeDestroy;
        }
    }
}