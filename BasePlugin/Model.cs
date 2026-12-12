// <copyright file="Model.cs" company="SIM Automation">
// Copyright (c) SIM Automation. All rights reserved.
// </copyright>

namespace SIM.SldWorks.BasePlugin;

using System;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

public class Model : IDisposable
{
    private readonly Action<Model> onDestroyed;

    public IModelDoc2 UnsafeObject { get; }

    public IntPtr ComPointer { get; }

    public swDocumentTypes_e DocumentType { get; }

    public string FilePath { get; private set; }

    public bool IsPart => this.DocumentType == swDocumentTypes_e.swDocPART;

    public bool IsAssembly => this.DocumentType == swDocumentTypes_e.swDocASSEMBLY;

    public bool IsDrawing => this.DocumentType == swDocumentTypes_e.swDocDRAWING;

    internal Model(IModelDoc2 rawModel, IntPtr comPointer, Action<Model> onDestroyed)
    {
        this.UnsafeObject = rawModel ?? throw new ArgumentNullException(nameof(rawModel));
        this.ComPointer = comPointer;
        this.onDestroyed = onDestroyed;

        this.DocumentType = (swDocumentTypes_e)this.UnsafeObject.GetType();
        this.FilePath = this.UnsafeObject.GetPathName() ?? string.Empty;

        this.RegisterDestroyEvent();
    }

    internal void RefreshFilePath()
    {
        this.FilePath = this.UnsafeObject.GetPathName() ?? string.Empty;
    }

    private void RegisterDestroyEvent()
    {
        if (this.UnsafeObject is PartDoc part)
        {
            part.DestroyNotify2 += this.OnNativeDestroy;
        }
        else if (this.UnsafeObject is AssemblyDoc assembly)
        {
            assembly.DestroyNotify2 += this.OnNativeDestroy;
        }
        else if (this.UnsafeObject is DrawingDoc drawing)
        {
            drawing.DestroyNotify2 += this.OnNativeDestroy;
        }
    }

    private void UnregisterDestroyEvent()
    {
        if (this.UnsafeObject is PartDoc part)
        {
            part.DestroyNotify2 -= this.OnNativeDestroy;
        }
        else if (this.UnsafeObject is AssemblyDoc assembly)
        {
            assembly.DestroyNotify2 -= this.OnNativeDestroy;
        }
        else if (this.UnsafeObject is DrawingDoc drawing)
        {
            drawing.DestroyNotify2 -= this.OnNativeDestroy;
        }
    }

    private int OnNativeDestroy(int destroyType)
    {
        this.UnregisterDestroyEvent();
        this.onDestroyed.Invoke(this);
        return 0;
    }

    public string GetCustomProperty(string propertyName, string configuration = "")
    {
        var mgr = this.UnsafeObject.Extension.CustomPropertyManager[configuration];
        mgr.Get6(propertyName, false, out _, out string resolvedValue, out _, out _);
        return resolvedValue ?? string.Empty;
    }

    public void SetCustomProperty(string propertyName, string value, string configuration = "")
    {
        var mgr = this.UnsafeObject.Extension.CustomPropertyManager[configuration];
        mgr.Add3(
            propertyName,
            (int)swCustomInfoType_e.swCustomInfoText,
            value,
            (int)swCustomPropertyAddOption_e.swCustomPropertyDeleteAndAdd);
    }

    public void Dispose()
    {
        this.UnregisterDestroyEvent();
    }
}
