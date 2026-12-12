// <copyright file="PluginLoadContext.cs" company="SIM Automation">
// Copyright (c) SIM Automation. All rights reserved.
// </copyright>

namespace SIM.SldWorks.Bootloader;

using System.Reflection;
using System.Runtime.Loader;

public class PluginLoadContext : AssemblyLoadContext
{
    private readonly AssemblyDependencyResolver resolver;

    public PluginLoadContext(string pluginPath)
        : base(isCollectible: true)
    {
        this.resolver = new AssemblyDependencyResolver(pluginPath);
    }

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        if (assemblyName.Name != null && (
            assemblyName.Name == "SIM.SldWorks.Abstractions" ||
            assemblyName.Name.StartsWith("SolidWorks.Interop") ||
            assemblyName.Name == "SolidWorksTools"))
        {
            return null;
        }

        string? assemblyPath = this.resolver.ResolveAssemblyToPath(assemblyName);
        return assemblyPath != null ? LoadFromAssemblyPath(assemblyPath) : null;
    }
}
