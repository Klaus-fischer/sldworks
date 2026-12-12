// <copyright file="DocumentManager.cs" company="SIM Automation">
// Copyright (c) SIM Automation. All rights reserved.
// </copyright>

namespace SIM.SldWorks.BasePlugin;

using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Runtime.InteropServices;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;
using SW = SolidWorks.Interop.sldworks;

public class DocumentManager : IDisposable
{
    private readonly SW.SldWorks swApp;
    private readonly ConcurrentDictionary<IntPtr, Model> documents = new();

    public event Action<Model>? ModelOpened;

    public event Action<Model, int, string>? ModelSaved;

    public event Action<Model>? ModelClosing;

    public event Action<Model>? SelectionChanged;

    public DocumentManager(SW.ISldWorks swApp)
    {
        this.swApp = (SW.SldWorks)swApp;

        this.swApp.FileOpenPostNotify += this.OnFileOpenPost;
        this.swApp.FileNewNotify2 += this.OnFileNew;
        this.swApp.FileCloseNotify += this.OnFileClosePre;

        if (this.swApp.GetDocuments() is object[] docs)
        {
            foreach (var obj in docs)
            {
                if (obj is IModelDoc2 doc)
                {
                    this.RegisterDocument(doc, raiseOpenedEvent: false);
                }
            }
        }
    }

    public Model? GetOrCreate(IModelDoc2? rawModel)
    {
        if (rawModel == null)
        {
            return null;
        }

        return this.RegisterDocument(rawModel, raiseOpenedEvent: false);
    }

    private Model RegisterDocument(IModelDoc2 rawModel, bool raiseOpenedEvent)
    {
        IntPtr pUnk = Marshal.GetIUnknownForObject(rawModel);
        Marshal.Release(pUnk);

        bool isNew = false;
        var model = this.documents.GetOrAdd(pUnk, ptr =>
        {
            isNew = true;
            this.RegisterEvents(rawModel);
            var type = (swDocumentTypes_e)rawModel.GetType();

            Model model = type switch
            {
                swDocumentTypes_e.swDocPART => new PartModel(rawModel, ptr),
                swDocumentTypes_e.swDocASSEMBLY => new AssemblyModel(rawModel, ptr),
                swDocumentTypes_e.swDocDRAWING => new DrawingModel(rawModel, ptr),
                swDocumentTypes_e.swDocIMPORTED_PART => new PartModel(rawModel, ptr),
                swDocumentTypes_e.swDocIMPORTED_ASSEMBLY => new AssemblyModel(rawModel, ptr),
                _ => new VoidModel(rawModel, ptr),
            };

            model.OnDestroyed += this.OnModelDestroyed;
            return model;
        });

        if (isNew && raiseOpenedEvent)
        {
            this.ModelOpened?.Invoke(model);
        }

        return model;
    }

    private void RegisterEvents(IModelDoc2 doc)
    {
        if (doc is PartDoc part)
        {
            this.RegisterPartEvents(part);
        }
        else if (doc is AssemblyDoc assembly)
        {
            this.RegisterAssemblyEvents(assembly);
        }
        else if (doc is DrawingDoc drawing)
        {
            this.RegisterDrawingEvents(drawing);
        }
    }

    private void RegisterPartEvents(PartDoc part)
    {
        part.FileSavePostNotify += this.OnDocumentSaved;
        part.NewSelectionNotify += this.OnDocumentSelectionChanged;
    }

    private void RegisterAssemblyEvents(AssemblyDoc assembly)
    {
        assembly.FileSavePostNotify += this.OnDocumentSaved;
        assembly.NewSelectionNotify += this.OnDocumentSelectionChanged;
    }

    private void RegisterDrawingEvents(DrawingDoc drawing)
    {
        drawing.FileSavePostNotify += this.OnDocumentSaved;
        drawing.NewSelectionNotify += this.OnDocumentSelectionChanged;
    }

    private void UnregisterEvents(IModelDoc2 doc)
    {
        if (doc is PartDoc part)
        {
            this.UnregisterPartEvents(part);
        }
        else if (doc is AssemblyDoc assembly)
        {
            this.UnregisterAssemblyEvents(assembly);
        }
        else if (doc is DrawingDoc drawing)
        {
            this.UnregisterDrawingEvents(drawing);
        }
    }

    private void UnregisterPartEvents(PartDoc part)
    {
        part.FileSavePostNotify -= this.OnDocumentSaved;
        part.NewSelectionNotify -= this.OnDocumentSelectionChanged;
    }

    private void UnregisterAssemblyEvents(AssemblyDoc assembly)
    {
        assembly.FileSavePostNotify -= this.OnDocumentSaved;
        assembly.NewSelectionNotify -= this.OnDocumentSelectionChanged;
    }

    private void UnregisterDrawingEvents(DrawingDoc drawing)
    {
        drawing.FileSavePostNotify -= this.OnDocumentSaved;
        drawing.NewSelectionNotify -= this.OnDocumentSelectionChanged;
    }

    private int OnFileOpenPost(string fileName)
    {
        if (this.swApp.GetOpenDocumentByName(fileName) is IModelDoc2 doc)
        {
            this.RegisterDocument(doc, raiseOpenedEvent: true);
        }

        return 0;
    }

    private int OnFileNew(object newDoc, int docType, string templateName)
    {
        if (newDoc is IModelDoc2 doc)
        {
            this.RegisterDocument(doc, raiseOpenedEvent: true);
        }

        return 0;
    }

    private int OnFileClosePre(string fileName, int reason)
    {
        Model? targetModel = null;

        if (this.swApp.GetOpenDocumentByName(fileName) is IModelDoc2 rawDoc)
        {
            IntPtr pUnk = Marshal.GetIUnknownForObject(rawDoc);
            Marshal.Release(pUnk);
            this.documents.TryGetValue(pUnk, out targetModel);
        }

        // Fallback über den gecachten FilePath, falls GetOpenDocumentByName beim Schließen bereits null liefert
        targetModel ??= this.documents.Values.FirstOrDefault(
            m => m.FilePath.Equals(fileName, StringComparison.OrdinalIgnoreCase));

        if (targetModel != null)
        {
            this.CleanupModel(targetModel);
        }

        return 0;
    }

    private void OnModelDestroyed(Model model, int _)
    {
        this.CleanupModel(model);
    }

    private void CleanupModel(Model model)
    {
        if (this.documents.TryRemove(model.ComPointer, out _))
        {
            this.ModelClosing?.Invoke(model);
            this.UnregisterEvents(model.UnsafeObject);
            model.Dispose();
        }
    }

    private int OnDocumentSaved(int saveType, string fileName)
    {
        var rawDoc = (this.swApp.GetOpenDocumentByName(fileName) ?? this.swApp.ActiveDoc) as IModelDoc2;
        var model = this.GetOrCreate(rawDoc);

        if (model != null)
        {
            model.RefreshFilePath();
            this.ModelSaved?.Invoke(model, saveType, fileName);
        }

        return 0;
    }

    private int OnDocumentSelectionChanged()
    {
        var model = this.GetOrCreate(this.swApp.ActiveDoc as IModelDoc2);
        if (model != null)
        {
            this.SelectionChanged?.Invoke(model);
        }

        return 0;
    }

    public void Dispose()
    {
        this.swApp.FileOpenPostNotify -= this.OnFileOpenPost;
        this.swApp.FileNewNotify2 -= this.OnFileNew;
        this.swApp.FileCloseNotify -= this.OnFileClosePre;

        foreach (var model in this.documents.Values)
        {
            this.UnregisterEvents(model.UnsafeObject);
            model.Dispose();
        }

        this.documents.Clear();
    }
}
