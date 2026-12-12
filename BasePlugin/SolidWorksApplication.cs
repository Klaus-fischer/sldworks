// <copyright file="SolidWorksApplication.cs" company="SIM Automation">
// Copyright (c) SIM Automation. All rights reserved.
// </copyright>

namespace SIM.SldWorks.BasePlugin;

using System;
using SolidWorks.Interop.sldworks;

public class SolidWorksApplication : IDisposable
{
    public ISldWorks UnsafeObject { get; }

    public DocumentManager Documents { get; }

    public Model? ActiveModel => this.Documents.GetOrCreate(this.UnsafeObject.ActiveDoc as IModelDoc2);

    public SolidWorksApplication(ISldWorks swApp)
    {
        this.UnsafeObject = swApp;
        this.Documents = new DocumentManager(swApp);
    }

    public void Dispose()
    {
        this.Documents.Dispose();
    }
}
