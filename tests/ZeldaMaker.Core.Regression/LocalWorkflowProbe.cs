using ZeldaMaker.Core;
using ZeldaMaker.GameBoy;

internal static class LocalWorkflowProbe
{
    // One authorized local workflow using production components. This does
    // not execute an emulator or certify all native editing categories.
    public static int Run(string romPath)
    {
        string? directory=null;
        try
        {
            romPath=Path.GetFullPath(romPath);
            var source=VerifiedRom.Open(romPath);
            var renderer=new LadxOverworldRenderer(source);
            var catalog=new OverworldAssetCatalog(renderer);
            var original=Enumerable.Range(0,source.Reader.BankCount)
                .SelectMany(b=>source.Reader.CopyBytes(b,0,BankedRomReader.BankSize)).ToArray();
            var initial=new WorkspaceProject("Workflow check",source.Sha256,
                new ProjectState(new ProjectId(Guid.NewGuid())),LinkAwakeningDxProfile.DefaultEditorRoom);
            var empty=NativeRomBuild.Build(source,renderer,catalog,initial);
            Require(empty.Rom.SequenceEqual(original)&&empty.EditedCells==0,"byte-identical no-op");
            Console.WriteLine("PASS exact-source and byte-identical no-op");
            DraftAppearance? Resolve(AssetId id,RoomId room,int page)
            {
                var asset=catalog.Assets.Single(a=>a.Id==id);
                var preview=catalog.Preview(asset,new AssetRoomContext(room.Room,room.Variant=="alternate-candidate"),page);
                return preview.Frame is null?null:new DraftAppearance(AssetFootprint.Cells(asset),preview.Frame);
            }
            // Prefer a nearby ordinary primary room. Derive a candidate from
            // actual direct native records and run the real builder to verify.
            WorkspaceProject? chosen=null;
            NativeBuildResult? built=null;
            OverworldAssetDefinition? selected=null;
            Cell? target=null;
            foreach(int slot in Enumerable.Range(0,256).OrderBy(s=>s==0xA1?0:s==0xA2?1:2).ThenBy(s=>s))
            {
                var context=new AssetRoomContext(slot,false);
                var evidence=NativeFootprintEvidence.Read(renderer,context);
                var direct=evidence.Commands.Where(c=>c.CompleteMatch&&c.Cells.Count==1&&
                    c.Binding.Command.Kind==NativeCommandKind.Object).ToArray();
                var candidates=catalog.Assets.Where(a=>a.Kind==OverworldAssetKind.OverlayTile&&a.ObservedIn(context)&&
                    direct.Any(c=>c.Binding.Id.Value==a.NativeId)).ToArray();
                foreach(var cell in direct)
                {
                    if(chosen is not null) break;
                    foreach(var asset in candidates.Where(a=>a.NativeId!=cell.Binding.Id.Value))
                    {
                        var room=new RoomId("overworld",slot,"primary");
                        var project=new WorkspaceProject("Workflow check",source.Sha256,
                            new ProjectState(new ProjectId(Guid.NewGuid())),room);
                        var editor=new GraphicDraftEditor(project.Session,Resolve);
                        var anchor=new Cell(cell.Cells[0].X,cell.Cells[0].Y);
                        try
                        {
                            if(editor.Place(room,asset.Id,anchor,0).Result!=EditResult.Applied) continue;
                            var plan=NativeRomBuild.PlanPlacement(source,renderer,catalog,room,asset.Id,anchor);
                            if(plan is null) continue;
                            var result=NativeRomBuild.Build(source,renderer,catalog,project);
                            Require(result.Rom[plan.StreamOffset]==plan.After&&result.Rom[plan.OverlayOffset]==plan.After,
                                "shared native plan matches build");
                            if(result.EditedCells!=1) continue;
                            editor.ValidateRestoredState();
                            var baseFrame=renderer.RenderNativeRoom(slot,0).CompleteFrame();
                            if(baseFrame is null||editor.Compose(room,baseFrame,0).Pixels.SequenceEqual(baseFrame.Pixels)) continue;
                            chosen=project;built=result;selected=asset;target=anchor;break;
                        }
                        catch(InvalidDataException) { }
                    }
                }
                if(chosen is not null) break;
            }
            Require(chosen is not null&&built is not null&&selected is not null&&target is not null,
                "supported visible native substitution");
            var p=chosen!;var resultBuilt=built!;var assetSelected=selected!;var anchorSelected=target!;
            var state=p.Session.State;
            Require(p.Session.Undo()&&p.Session.State.Placements.Count==0&&p.Session.Redo()&&
                ReferenceEquals(p.Session.State,state),"undo and redo");
            directory=Path.Combine(Path.GetTempPath(),"ZM-Workflow-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            var doc=ProjectDocumentCodec.Capture(p,romPath,0,3,false);
            var saved=ProjectFileStore.Save(Path.Combine(directory,"workflow.zmp"),doc,null,
                Path.Combine(directory,"recovery"));
            var opened=ProjectFileStore.Open(saved.File.Path);
            var restored=new WorkspaceProject(opened.Document.Name,opened.Document.SourceIdentity,
                ProjectDocumentCodec.Restore(opened.Document),new RoomId(opened.Document.Room.Map,
                    opened.Document.Room.Room,opened.Document.Room.Variant));
            new GraphicDraftEditor(restored.Session,Resolve).ValidateRestoredState();
            var again=NativeRomBuild.Build(source,renderer,catalog,restored);
            Require(!restored.HasEdits&&again.Rom.SequenceEqual(resultBuilt.Rom)&&
                again.Ips.SequenceEqual(resultBuilt.Ips),"project round-trip and deterministic rebuild");
            string output=NativeOutputFile.WriteNew(Path.Combine(directory,"workflow.gbc"),again.Rom,".gbc");
            string patch=NativeOutputFile.WriteNew(Path.Combine(directory,"workflow.ips"),again.Ips,".ips");
            Require(NativeIps.Apply(original,File.ReadAllBytes(patch)).SequenceEqual(File.ReadAllBytes(output))&&
                NativeRomBuild.GlobalChecksum(again.Rom)==((again.Rom[0x14E]<<8)|again.Rom[0x14F])&&
                VerifiedRom.Open(romPath).Sha256==source.Sha256,"IPS, checksum and source preservation");
            Console.WriteLine("PASS visible draft, undo/redo, save/reopen, deterministic native build, IPS, original preserved");
            Console.WriteLine($"ROOM {p.Session.CurrentRoom.Room:X2}; ASSET {assetSelected.Name}; SEARCH {assetSelected.Id.Value}; CELL {anchorSelected.X},{anchorSelected.Y}");
            Console.WriteLine($"Changed cells={again.EditedCells}; ROM bytes={again.ChangedBytes}");
            Console.WriteLine("PASS_LOCAL_WORKFLOW (production non-GUI path; Windows UI and actual gameplay not run)");
            // Deliberately retain this uniquely owned folder for practical
            // reopen and play; never delete existing user files.
            Console.WriteLine($"Project: {saved.File.Path}");
            Console.WriteLine($"ROM: {output}");
            Console.WriteLine($"IPS: {patch}");
            return 0;
        }
        catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            Console.WriteLine("WORKFLOW_BLOCKED: "+ex.Message);
            if(directory is not null) Console.WriteLine("Owned candidate folder retained: "+directory);
            return 1;
        }
    }

    private static void Require(bool condition,string field)
    {
        if(!condition) throw new InvalidDataException("Workflow check failed: "+field);
    }
}
