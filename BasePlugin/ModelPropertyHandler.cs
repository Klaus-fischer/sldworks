// <copyright file="ModelPropertyHandler.cs" company="SIM Automation">
// Copyright (c) SIM Automation. All rights reserved.
// </copyright>

namespace SIM.SldWorks.BasePlugin;

using System;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

public interface IPropertyHandler
{
    string? this[string propertyName] { get; set; }
}

internal sealed class ModelPropertyHandler : IPropertyHandler
{
    private readonly Func<IModelDoc2> pointerToModelDoc;
    private readonly string propertyName;

    private ICustomPropertyManager? CPM
        => this.pointerToModelDoc()?.Extension.CustomPropertyManager[this.propertyName];

    public ModelPropertyHandler(Func<IModelDoc2> pointerToModelDoc, string configrationName)
    {
        this.pointerToModelDoc = pointerToModelDoc;
        this.propertyName = configrationName;
    }

    public string? this[string propertyName]
    {
        get
        {
            if (this.CPM is null)
            {
                return null;
            }

            this.CPM.Get6(propertyName, false, out _, out string resolvedValue, out _, out _);

            return resolvedValue;
        }

        set
        {
            if (this.CPM is null)
            {
                return;
            }

            if (value is null)
            {
                this.CPM.Delete2(propertyName);
                return;
            }

            this.CPM.Add3(
                propertyName,
                (int)swCustomInfoType_e.swCustomInfoText,
                value,
                (int)swCustomPropertyAddOption_e.swCustomPropertyDeleteAndAdd);
        }
    }
}
