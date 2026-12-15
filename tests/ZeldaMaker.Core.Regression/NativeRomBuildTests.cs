using ZeldaMaker.Core;
using ZeldaMaker.GameBoy;

internal static class NativeRomBuildTests
{
    public static void Run(Action<string,bool> check)
    {
        var original=new byte[VerifiedRom.Size];
        original[0x14E]=0x12;original[0x14F]=0x34;
        var empty=NativeRomBuild.Apply(original,Array.Empty<NativeByteEdit>(),0);
        check("native-build-noop",empty.Rom.SequenceEqual(original)&&empty.Ips.SequenceEqual("PATCHEOF"u8.ToArray())&&empty.ChangedBytes==0);
        var changes=new[]{new NativeByteEdit(0x4000,0,9),new NativeByteEdit(0x8000,0,9)};
        var result=NativeRomBuild.Apply(original,changes,1);
        var again=NativeRomBuild.Apply(original,changes.Reverse(),1);
        check("native-build-deterministic",result.Rom.SequenceEqual(again.Rom)&&result.Ips.SequenceEqual(again.Ips)&&
            result.Rom[0x4000]==9&&result.Rom[0x8000]==9&&result.Rom[0x14E]==0&&result.Rom[0x14F]==18&&
            NativeRomBuild.GlobalChecksum(result.Rom)==18&&NativeIps.Apply(original,result.Ips).SequenceEqual(result.Rom)&&
            original[0x14E]==0x12&&original[0x4000]==0&&
            Enumerable.Range(0,original.Length).All(i=>i is 0x14E or 0x14F or 0x4000 or 0x8000||original[i]==result.Rom[i]));
        bool Reject(Action action)
        { try {action();return false;}catch(InvalidDataException){return true;} }
        check("native-build-rejection",Reject(()=>NativeRomBuild.Apply(original,new[]{new NativeByteEdit(0x4000,1,2)},1))&&
            Reject(()=>NativeRomBuild.Apply(original,new[]{changes[0],changes[0]},2))&&
            Reject(()=>NativeRomBuild.Apply(original,new[]{new NativeByteEdit(0x14E,0x12,2)},1))&&
            Reject(()=>NativeIps.Apply(original,result.Ips[..^1])));
        string directory=Path.Combine(Path.GetTempPath(),"ZM-NativeOutput-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            string target=Path.Combine(directory,"candidate.gbc");
            NativeOutputFile.WriteNew(target,result.Rom,".gbc");
            bool blocked=false;
            try { _=NativeOutputFile.WriteNew(target,original,".gbc"); } catch(IOException) {blocked=true;}
            string patch=Path.Combine(directory,"candidate.ips");
            NativeOutputFile.WriteNew(patch,result.Ips,".ips");
            check("native-output-new-file",blocked&&File.ReadAllBytes(target).SequenceEqual(result.Rom)&&
                NativeIps.Apply(original,File.ReadAllBytes(patch)).SequenceEqual(result.Rom));
        }
        finally {Directory.Delete(directory,true);}
        var context=new BackgroundContext(2,3,0,0x23,0x4000);
        var cells=new byte[80];cells[11]=4;cells[12]=9;
        var overlay=new NativeOverworld(6,new(0x26,0,80),cells,context,null);
        var commands=new[]{new NativeCommand(0x102,NativeCommandKind.Object,0x11,4,0,0,0,2),
            new NativeCommand(0x104,NativeCommandKind.Object,0x12,9,0,0,0,2)};
        var room=new NativeRoomRecord(6,new RoomId("overworld",6,"primary"),NativeRoomGroup.Overworld,
            RoomEvidence.Primary,new(new(9,12),9,0x4100),new(9,0x100,0x107,3,0,commands),null);
        var bindings=commands.Select((c,i)=>new NativeObjectBinding(new(NativeDomain.Object,6,"primary",i),
            new(NativeRoomGroup.Overworld,c.Operand1),c)).ToArray();
        var evidence=NativeFootprintEvidence.Analyze(cells,bindings,Array.Empty<NativeOverworldMacro>());
        var plan=NativeCellReplacement.Plan(room,overlay,evidence,new Cell(1,1),9,_=>0,true,Array.Empty<NativeEntity>());
        check("native-cell-plan",plan==new NativeCellPlan(9*0x4000+0x103,0x26*0x4000+11,4,9)&&
            NativeCellReplacement.Plan(room,overlay,evidence,new Cell(1,1),4,_=>0,true,Array.Empty<NativeEntity>()) is null);
        var runCells=new byte[80];runCells[11]=runCells[12]=runCells[13]=4;runCells[21]=9;
        var runOverlay=overlay with {Overlay=runCells};
        var raw=new byte[VerifiedRom.Size];
        raw[9*0x4000+12]=0;raw[9*0x4000+13]=0x41;
        new byte[]{3,0,0x83,0x11,4,0x21,9,0xE0,1,2,3,4,0xFE}.CopyTo(raw,9*0x4000+0x100);
        var reader=new BankedRomReader(raw);
        var runStream=NativeStreams.ReadRoom(reader,9,0x100);
        var runRoom=room with {Stream=runStream};
        var runBindings=runStream.Commands.Where(c=>c.Kind!=NativeCommandKind.Warp)
            .Select((c,i)=>new NativeObjectBinding(new(NativeDomain.Object,6,"primary",i),
                NativeModelRules.ObjectId(NativeRoomGroup.Overworld,c),c)).ToArray();
        var runEvidence=NativeFootprintEvidence.Analyze(runCells,runBindings,Array.Empty<NativeOverworldMacro>());
        var runPlan=NativeCellReplacement.Plan(runRoom,runOverlay,runEvidence,new Cell(2,1),9,_=>0,true,Array.Empty<NativeEntity>())!;
        var split=NativeRoomWriter.Rewrite(reader,runStream,new[]{runPlan});
        check("native-run-cell-split",runPlan.RunIndex==1&&
            split.SequenceEqual(new byte[]{3,0,0x11,4,0x12,9,0x13,4,0x21,9,0xE0,1,2,3,4,0xFE})&&
            reader.CopyBytes(9,0x100,13).SequenceEqual(new byte[]{3,0,0x83,0x11,4,0x21,9,0xE0,1,2,3,4,0xFE}));
        var endpoint=NativeCellReplacement.Plan(runRoom,runOverlay,runEvidence,new Cell(1,1),9,_=>0,true,Array.Empty<NativeEntity>())!;
        var combined=NativeRoomWriter.Rewrite(reader,runStream,new[]{runPlan,endpoint});
        check("native-run-combined",combined.SequenceEqual(new byte[]{3,0,0x82,0x11,9,0x13,4,0x21,9,0xE0,1,2,3,4,0xFE})&&
            Reject(()=>NativeRoomWriter.Rewrite(reader,runStream,new[]{runPlan,runPlan})));
        var relocated=NativeRomBuild.Apply(raw,NativeRoomWriter.StorageEdits(reader,runRoom,0x3000,split),1);
        var relocatedReader=new BankedRomReader(relocated.Rom);
        check("native-room-relocation",relocatedReader.ReadUInt16(9,12)==0x7000&&
            relocatedReader.CopyBytes(9,0x3000,split.Length).SequenceEqual(split)&&
            relocatedReader.CopyBytes(9,0x100,13).SequenceEqual(reader.CopyBytes(9,0x100,13))&&
            NativeStreams.ReadRoom(relocatedReader,9,0x3000).EndExclusive==0x3000+split.Length&&
            Reject(()=>NativeRoomWriter.StorageEdits(reader,runRoom,0x100,split))&&
            Reject(()=>NativeRoomWriter.StorageEdits(reader,runRoom,0x3FFF,split))&&
            Reject(()=>NativeRoomWriter.StorageEdits(reader,runRoom,0x101,split)));
        // Synthetic base ground/solid tree IDs, preserving the original
        // object stream and adding one real compound command.
        var treeCells=Enumerable.Repeat((byte)4,80).ToArray();
        var treeOverlay=overlay with {Overlay=treeCells};
        var treeRoom=runRoom with {Stream=runStream with {Floor=4}};
        var treeEvidence=NativeFootprintEvidence.Analyze(treeCells,Array.Empty<NativeObjectBinding>(),
            Array.Empty<NativeOverworldMacro>());
        var macro=new NativeOverworldMacro(0xF5,new(0x24,0),NativeMacroContextRule.UnderlyingObjects,2,
            new[]{new NativeMacroCell(0,0,new byte[]{32,36}),new NativeMacroCell(1,0,new byte[]{33,37}),
                new NativeMacroCell(0,1,new byte[]{34,38,40}),new NativeMacroCell(1,1,new byte[]{35,39,41})});
        byte Physics(byte id)=>(byte)(id>=32?1:0);
        var tree=NativeTreePlacement.Plan(treeRoom,treeOverlay,treeEvidence,macro,new Cell(3,3),
            Physics,true,Array.Empty<NativeEntity>(),Array.Empty<NativeWarp>());
        var withTree=NativeRoomWriter.Rewrite(reader,treeRoom.Stream!,Array.Empty<NativeCellPlan>(),new[]{tree});
        check("native-tree-placement",tree.Position==0x33&&tree.OverlayEdits.Count==4&&
            tree.OverlayEdits.Select(e=>e.After).SequenceEqual(new byte[]{32,33,34,35})&&
            tree.OverlayEdits.Select(e=>e.Offset).SequenceEqual(new[]{33,34,43,44}.Select(i=>0x26*0x4000+i))&&
            withTree[..^3].SequenceEqual(new byte[]{3,4,0x83,0x11,4,0x21,9,0xE0,1,2,3,4})&&
            withTree[^3..].SequenceEqual(new byte[]{0x33,0xF5,0xFE}));
        check("native-tree-rejection",Reject(()=>NativeTreePlacement.Plan(treeRoom,treeOverlay,treeEvidence,macro,
            new Cell(8,3),Physics,true,Array.Empty<NativeEntity>(),Array.Empty<NativeWarp>()))&&
            Reject(()=>NativeTreePlacement.Plan(treeRoom,treeOverlay,treeEvidence,macro,new Cell(3,3),
                Physics,true,new[]{new NativeEntity(0,0x44,1)},Array.Empty<NativeWarp>()))&&
            Reject(()=>NativeTreePlacement.Plan(treeRoom,treeOverlay,treeEvidence,macro,new Cell(3,3),
                _=>0,true,Array.Empty<NativeEntity>(),Array.Empty<NativeWarp>()))&&
            Reject(()=>NativeTreePlacement.Plan(treeRoom,treeOverlay,treeEvidence,macro with {Id=0xFD},new Cell(3,3),
                Physics,true,Array.Empty<NativeEntity>(),Array.Empty<NativeWarp>())));
        var originalTreeRaw=new byte[VerifiedRom.Size];
        new byte[]{3,4,0x33,0xF5,0x21,9,0xFE}.CopyTo(originalTreeRaw,9*0x4000+0x100);
        var originalTreeReader=new BankedRomReader(originalTreeRaw);
        var originalTreeStream=NativeStreams.ReadRoom(originalTreeReader,9,0x100);
        var originalTreeRoom=room with {Stream=originalTreeStream};
        var originalTreeCells=Enumerable.Repeat((byte)4,80).ToArray();
        originalTreeCells[33]=32;originalTreeCells[34]=33;originalTreeCells[43]=34;
        originalTreeCells[44]=35;originalTreeCells[21]=9;
        var originalTreeOverlay=overlay with {Overlay=originalTreeCells};
        var originalTreeBindings=originalTreeStream.Commands.Select((c,i)=>
            new NativeObjectBinding(new(NativeDomain.Object,6,"primary",i),
                NativeModelRules.ObjectId(NativeRoomGroup.Overworld,c),c)).ToArray();
        var originalTreeEvidence=NativeFootprintEvidence.Analyze(originalTreeCells,originalTreeBindings,new[]{macro});
        var removal=NativeTreePlacement.PlanRemoval(originalTreeRoom,originalTreeOverlay,originalTreeEvidence,
            macro,new Cell(3,3),Physics,true,Array.Empty<NativeEntity>(),Array.Empty<NativeWarp>());
        check("native-original-tree-removal",NativeTreePlacement.RemovalAnchor(originalTreeEvidence,new Cell(4,4))==new Cell(3,3)&&
            removal.RemovedCommandOffset==0x102&&removal.OverlayEdits.Count==4&&
            removal.OverlayEdits.All(e=>e.After==4)&&
            NativeRoomWriter.Rewrite(originalTreeReader,originalTreeStream,Array.Empty<NativeCellPlan>(),new[]{removal})
                .SequenceEqual(new byte[]{3,4,0x21,9,0xFE})&&
            originalTreeReader.CopyBytes(9,0x100,7).SequenceEqual(new byte[]{3,4,0x33,0xF5,0x21,9,0xFE}));
        check("native-original-tree-removal-rejection",
            Reject(()=>NativeTreePlacement.PlanRemoval(originalTreeRoom with {Stream=originalTreeStream with {Floor=32}},
                originalTreeOverlay,originalTreeEvidence,macro,new Cell(3,3),Physics,true,Array.Empty<NativeEntity>(),Array.Empty<NativeWarp>()))&&
            Reject(()=>NativeTreePlacement.PlanRemoval(originalTreeRoom,originalTreeOverlay,originalTreeEvidence,
                macro,new Cell(3,3),Physics,false,Array.Empty<NativeEntity>(),Array.Empty<NativeWarp>()))&&
            Reject(()=>NativeTreePlacement.PlanRemoval(originalTreeRoom,originalTreeOverlay,originalTreeEvidence,
                macro,new Cell(3,3),Physics,true,new[]{new NativeEntity(0,0x44,1)},Array.Empty<NativeWarp>()))&&
            Reject(()=>NativeRoomWriter.Rewrite(originalTreeReader,originalTreeStream,Array.Empty<NativeCellPlan>(),
                new[]{removal with {RemovedCommandOffset=0x104}})));

        // Complete visible corner and run-member removals use the same
        // four-cell restore, without allowing partial or wrapped commands.
        var edgeRaw=new byte[VerifiedRom.Size];
        new byte[]{3,4,0x83,0x00,0xF5,0x66,0xF5,0xFE}.CopyTo(edgeRaw,9*0x4000+0x100);
        var edgeReader=new BankedRomReader(edgeRaw);
        var edgeStream=NativeStreams.ReadRoom(edgeReader,9,0x100);
        var edgeRoom=room with {Stream=edgeStream};
        var edgeCells=Enumerable.Repeat((byte)4,80).ToArray();
        void PaintTree(int x,int y)
        {
            edgeCells[y*10+x]=32;edgeCells[y*10+x+1]=33;
            edgeCells[(y+1)*10+x]=34;edgeCells[(y+1)*10+x+1]=35;
        }
        PaintTree(0,0);PaintTree(2,0);PaintTree(4,0);PaintTree(6,6);
        var edgeOverlay=overlay with {Overlay=edgeCells};
        var edgeBindings=edgeStream.Commands.Select((c,i)=>
            new NativeObjectBinding(new(NativeDomain.Object,6,"primary",i),
                NativeModelRules.ObjectId(NativeRoomGroup.Overworld,c),c)).ToArray();
        var edgeEvidence=NativeFootprintEvidence.Analyze(edgeCells,edgeBindings,new[]{macro});
        NativeTreePlacement RemoveAt(Cell a)=>NativeTreePlacement.PlanRemoval(edgeRoom,edgeOverlay,
            edgeEvidence,macro,a,Physics,true,Array.Empty<NativeEntity>(),Array.Empty<NativeWarp>());
        var middle=RemoveAt(new Cell(2,0));
        var last=RemoveAt(new Cell(6,6));
        check("native-tree-edge-removal",last.OverlayEdits.Count==4&&
            NativeTreePlacement.RemovalAnchor(edgeEvidence,new Cell(7,7))==new Cell(6,6)&&
            NativeRoomWriter.Rewrite(edgeReader,edgeStream,Array.Empty<NativeCellPlan>(),new[]{last})
                .SequenceEqual(new byte[]{3,4,0x83,0x00,0xF5,0xFE})&&
            !NativeTreePlacement.CompleteVisible(new Cell(9,0))&&
            !NativeTreePlacement.CompleteVisible(new Cell(0,7)));
        check("native-tree-run-removal",middle.OverlayEdits.Count==4&&
            NativeTreePlacement.RemovalAnchor(edgeEvidence,new Cell(3,1))==new Cell(2,0)&&
            NativeRoomWriter.Rewrite(edgeReader,edgeStream,Array.Empty<NativeCellPlan>(),new[]{middle})
                .SequenceEqual(new byte[]{3,4,0x00,0xF5,0x04,0xF5,0x66,0xF5,0xFE})&&
            NativeRoomWriter.Rewrite(edgeReader,edgeStream,Array.Empty<NativeCellPlan>(),
                new[]{RemoveAt(new Cell(0,0)),middle})
                .SequenceEqual(new byte[]{3,4,0x04,0xF5,0x66,0xF5,0xFE})&&
            Reject(()=>NativeRoomWriter.Rewrite(edgeReader,edgeStream,Array.Empty<NativeCellPlan>(),
                new[]{middle,middle})));
        var verticalRaw=new byte[VerifiedRom.Size];
        new byte[]{3,4,0xC3,0x08,0xF5,0xFE}.CopyTo(verticalRaw,9*0x4000+0x100);
        var verticalReader=new BankedRomReader(verticalRaw);
        var verticalStream=NativeStreams.ReadRoom(verticalReader,9,0x100);
        var verticalCells=Enumerable.Repeat((byte)4,80).ToArray();
        for(int y=0;y<=4;y+=2)
        {
            verticalCells[y*10+8]=32;verticalCells[y*10+9]=33;
            verticalCells[(y+1)*10+8]=34;verticalCells[(y+1)*10+9]=35;
        }
        var verticalEvidence=NativeFootprintEvidence.Analyze(verticalCells,
            new[]{new NativeObjectBinding(new(NativeDomain.Object,6,"primary",0),
                new(NativeRoomGroup.Overworld,0xF5),verticalStream.Commands[0])},new[]{macro});
        var verticalRemoval=NativeTreePlacement.PlanRemoval(room with {Stream=verticalStream},
            overlay with {Overlay=verticalCells},verticalEvidence,macro,new Cell(8,0),
            Physics,true,Array.Empty<NativeEntity>(),Array.Empty<NativeWarp>());
        check("native-tree-vertical-run-removal",NativeTreePlacement.RemovalAnchor(verticalEvidence,new Cell(9,1))==new Cell(8,0)&&
            NativeRoomWriter.Rewrite(verticalReader,verticalStream,Array.Empty<NativeCellPlan>(),new[]{verticalRemoval})
                .SequenceEqual(new byte[]{3,4,0xC2,0x28,0xF5,0xFE})&&
            Reject(()=>NativeRoomWriter.Rewrite(verticalReader,verticalStream,Array.Empty<NativeCellPlan>(),
                new[]{verticalRemoval with {Position=0x18}})));
        // A right-edge run can retain its clipped last member when an
        // earlier member is removed, or remove that member alone.
        var clippedRaw=new byte[VerifiedRom.Size];
        new byte[]{3,4,0x83,0x25,0xF5,0x79,0xF5,0xFE}.CopyTo(clippedRaw,9*0x4000+0x100);
        // Deliberately relocate the table and handler from the reference
        // offsets: the real revision must be followed through its operands.
        const int call=0x3290,handlerOffset=0x2D00,tableOffset=0x2CD7;
        int border=0x4000+tableOffset;
        var pad=Enumerable.Range(0,12).Concat(Enumerable.Range(1,8)
            .SelectMany(y=>new[]{16*y,16*y+11})).Concat(Enumerable.Range(0x90,12))
            .Append(0xFF).Select(x=>(byte)x).ToArray();
        pad.CopyTo(clippedRaw,border);
        for(int i=0;i<3;i++)
        {
            int at=call+i*8;
            clippedRaw[at]=0x3E;clippedRaw[at+1]=new byte[]{1,0x36,0x21}[i];
            clippedRaw[at+2]=0xEA;clippedRaw[at+4]=0x21;clippedRaw[at+5]=0xCD;
        }
        clippedRaw[call+6]=(byte)(handlerOffset&255);
        clippedRaw[call+7]=(byte)((handlerOffset+0x4000)>>8);
        clippedRaw[call+24]=0xC3;
        int h=0x4000+handlerOffset;
        clippedRaw[h]=0x01;clippedRaw[h+1]=(byte)(tableOffset&255);
        clippedRaw[h+2]=(byte)((tableOffset+0x4000)>>8);
        clippedRaw[h+3]=0x0A;clippedRaw[h+4]=0xFE;clippedRaw[h+5]=0xFF;
        clippedRaw[h+6]=0x28;clippedRaw[h+7]=0x0C;
        clippedRaw[h+11]=0x21;clippedRaw[h+13]=0xD7;clippedRaw[h+14]=0x19;
        clippedRaw[h+15]=0x36;clippedRaw[h+16]=0xFF;clippedRaw[h+17]=0x03;
        clippedRaw[h+18]=0x18;clippedRaw[h+19]=0xEF;clippedRaw[h+20]=0xC9;
        var clippedReader=new BankedRomReader(clippedRaw);
        NativeTreePlacement.VerifyPaddedBorder(clippedReader);
        var clippedStream=NativeStreams.ReadRoom(clippedReader,9,0x100);
        var clippedCells=Enumerable.Repeat((byte)4,80).ToArray();
        for(int x=5;x<=9;x+=2)
        {
            clippedCells[20+x]=32;clippedCells[30+x]=34;
            if(x<9) {clippedCells[21+x]=33;clippedCells[31+x]=35;}
        }
        clippedCells[79]=32;
        var clippedEvidence=NativeFootprintEvidence.Analyze(clippedCells,
            clippedStream.Commands.Select((command,i)=>new NativeObjectBinding(
                new(NativeDomain.Object,6,"primary",i),NativeModelRules.ObjectId(NativeRoomGroup.Overworld,command),command)),
            new[]{macro});
        NativeTreePlacement ClipRemove(Cell anchor)=>NativeTreePlacement.PlanRemoval(room with {Stream=clippedStream},
            overlay with {Overlay=clippedCells},clippedEvidence,macro,anchor,Physics,true,
            Array.Empty<NativeEntity>(),Array.Empty<NativeWarp>());
        var right=ClipRemove(new Cell(9,2));var corner=ClipRemove(new Cell(9,7));
        check("native-tree-clipped-removal",right.OverlayEdits.Count==2&&corner.OverlayEdits.Count==1&&
            NativeTreePlacement.RemovalAnchor(clippedEvidence,new Cell(9,3))==new Cell(9,2)&&
            NativeRoomWriter.Rewrite(clippedReader,clippedStream,Array.Empty<NativeCellPlan>(),new[]{right,corner})
                .SequenceEqual(new byte[]{3,4,0x82,0x25,0xF5,0xFE})&&
            NativeRoomWriter.Rewrite(clippedReader,clippedStream,Array.Empty<NativeCellPlan>(),new[]{ClipRemove(new Cell(7,2))})
                .SequenceEqual(new byte[]{3,4,0x25,0xF5,0x29,0xF5,0x79,0xF5,0xFE})&&
            Reject(()=>ClipRemove(new Cell(10,2))));
        var badBorder=clippedRaw.ToArray();badBorder[border]=0xFF;
        var badCall=clippedRaw.ToArray();badCall[call+5]=0;
        var badHandler=clippedRaw.ToArray();badHandler[h+14]=0;
        var ambiguousCall=clippedRaw.ToArray();
        Array.Copy(clippedRaw,call,ambiguousCall,call+0x40,25);
        check("native-tree-border-guard",Reject(()=>NativeTreePlacement.VerifyPaddedBorder(new BankedRomReader(badBorder)))&&
            Reject(()=>NativeTreePlacement.VerifyPaddedBorder(new BankedRomReader(badCall)))&&
            Reject(()=>NativeTreePlacement.VerifyPaddedBorder(new BankedRomReader(badHandler)))&&
            Reject(()=>NativeTreePlacement.VerifyPaddedBorder(new BankedRomReader(ambiguousCall)))&&
            !NativeTreePlacement.HasVisibleAnchor(new Cell(15,0))&&!NativeTreePlacement.HasVisibleAnchor(new Cell(0,15)));
        // Left/top positions are native padding addresses, not x/y 15.
        var wrapRaw=new byte[VerifiedRom.Size];
        new byte[]{3,4,0x83,0x2F,0xF5,0xF5,0xF5,0xFE}.CopyTo(wrapRaw,9*0x4000+0x100);
        var wrapReader=new BankedRomReader(wrapRaw);
        var wrapStream=NativeStreams.ReadRoom(wrapReader,9,0x100);
        var wrapCells=Enumerable.Repeat((byte)4,80).ToArray();
        wrapCells[20]=33;wrapCells[30]=35;
        for(int x=1;x<=3;x+=2)
        {
            wrapCells[20+x]=32;wrapCells[21+x]=33;
            wrapCells[30+x]=34;wrapCells[31+x]=35;
        }
        wrapCells[5]=34;wrapCells[6]=35;
        var wrapEvidence=NativeFootprintEvidence.Analyze(wrapCells,
            wrapStream.Commands.Select((command,i)=>new NativeObjectBinding(
                new(NativeDomain.Object,6,"primary",i),NativeModelRules.ObjectId(NativeRoomGroup.Overworld,command),command)),
            new[]{macro});
        NativeTreePlacement WrappedRemove(Cell a)=>NativeTreePlacement.PlanRemoval(room with {Stream=wrapStream},
            overlay with {Overlay=wrapCells},wrapEvidence,macro,a,Physics,true,
            Array.Empty<NativeEntity>(),Array.Empty<NativeWarp>());
        var left=WrappedRemove(new Cell(0,2));var top=WrappedRemove(new Cell(5,0));
        check("native-tree-left-top-removal",left.Position==0x2F&&top.Position==0xF5&&
            left.OverlayEdits.Count==2&&top.OverlayEdits.Count==2&&
            NativeTreePlacement.RemovalAnchor(wrapEvidence,new Cell(0,3))==new Cell(0,2)&&
            NativeTreePlacement.RemovalAnchor(wrapEvidence,new Cell(6,0))==new Cell(5,0)&&
            NativeRoomWriter.Rewrite(wrapReader,wrapStream,Array.Empty<NativeCellPlan>(),new[]{left,top})
                .SequenceEqual(new byte[]{3,4,0x82,0x21,0xF5,0xFE}));
        var members=NativeTreePlacement.CommandMembers(new NativeCommand(0,NativeCommandKind.HorizontalRun,0x83,0x2D,0xF5,0,0,3));
        var reservedRaw=new byte[VerifiedRom.Size];
        new byte[]{3,4,0xC2,0x60,0xF5,0xFE}.CopyTo(reservedRaw,9*0x4000+0x100);
        var reservedReader=new BankedRomReader(reservedRaw);
        var reservedStream=NativeStreams.ReadRoom(reservedReader,9,0x100);
        var reservedCells=Enumerable.Repeat((byte)4,80).ToArray();
        reservedCells[60]=32;reservedCells[61]=33;reservedCells[70]=34;reservedCells[71]=35;
        var reservedEvidence=NativeFootprintEvidence.Analyze(reservedCells,
            new[]{new NativeObjectBinding(new(NativeDomain.Object,6,"primary",0),
                new(NativeRoomGroup.Overworld,0xF5),reservedStream.Commands[0])},new[]{macro});
        var reservedRemoval=NativeTreePlacement.PlanRemoval(room with {Stream=reservedStream},
            overlay with {Overlay=reservedCells},reservedEvidence,macro,new Cell(0,6),
            Physics,true,Array.Empty<NativeEntity>(),Array.Empty<NativeWarp>());
        check("native-tree-address-mapping",members.Count==3&&members[0].Anchor is null&&
            members[1].Anchor==new Cell(0,3)&&members[2].Anchor==new Cell(1,3)&&
            Enumerable.Range(0,256).All(p=>NativeTreePlacement.EncodedPosition(
                NativeTreePlacement.NativeStart((byte)p))==(byte)p)&&
            !NativeTreePlacement.CanEncodeDirect(0xA0)&&!NativeTreePlacement.CanEncodeDirect(0xE2)&&
            !NativeTreePlacement.CanEncodeDirect(0xFE)&&
            NativeRoomWriter.Rewrite(reservedReader,reservedStream,Array.Empty<NativeCellPlan>(),new[]{reservedRemoval})
                .SequenceEqual(new byte[]{3,4,0xC1,0x80,0xF5,0xFE})&&
            !NativeTreePlacement.CanRewrite(new NativeCommand(0,NativeCommandKind.HorizontalRun,0x82,0xDE,0xF5,0,0,3)));
        var overlapRaw=new byte[VerifiedRom.Size];
        new byte[]{3,4,0x22,9,0x22,0xF5,0x23,0xF5,0xFE}.CopyTo(overlapRaw,9*0x4000+0x100);
        var overlapReader=new BankedRomReader(overlapRaw);
        var overlapStream=NativeStreams.ReadRoom(overlapReader,9,0x100);
        var overlapCells=Enumerable.Repeat((byte)4,80).ToArray();
        overlapCells[22]=32;overlapCells[23]=36;overlapCells[24]=33;
        overlapCells[32]=34;overlapCells[33]=38;overlapCells[34]=35;
        NativeFootprintEvidence OverlapEvidence(byte[] cells)=>NativeFootprintEvidence.Analyze(cells,
            overlapStream.Commands.Select((command,i)=>new NativeObjectBinding(
                new(NativeDomain.Object,6,"primary",i),NativeModelRules.ObjectId(NativeRoomGroup.Overworld,command),command)),
            new[]{macro});
        var overlapEvidence=OverlapEvidence(overlapCells);
        NativeTreePlacement OverlapRemove(Cell a,byte[] cells)=>NativeTreePlacement.PlanRemoval(
            room with {Stream=overlapStream},overlay with {Overlay=cells},OverlapEvidence(cells),
            macro,a,Physics,true,Array.Empty<NativeEntity>(),Array.Empty<NativeWarp>());
        var firstOverlap=OverlapRemove(new Cell(2,2),overlapCells);
        var secondOverlap=OverlapRemove(new Cell(3,2),overlapCells);
        check("native-room-ordered-overlap",firstOverlap.OverlayEdits.Select(e=>e.After).SequenceEqual(new byte[]{9,32,4,34})&&
            secondOverlap.OverlayEdits.Select(e=>e.After).SequenceEqual(new byte[]{33,4,35,4})&&
            NativeTreePlacement.RemovalAnchor(overlapEvidence,new Cell(3,3))==new Cell(3,2)&&
            NativeRoomWriter.Rewrite(overlapReader,overlapStream,Array.Empty<NativeCellPlan>(),new[]{firstOverlap})
                .SequenceEqual(new byte[]{3,4,0x22,9,0x23,0xF5,0xFE}));
        var mismatch=overlapCells.ToArray();mismatch[23]=32;
        var hiddenRaw=new byte[VerifiedRom.Size];
        new byte[]{3,4,0x22,0xF5,0x22,0xF5,0xFE}.CopyTo(hiddenRaw,9*0x4000+0x100);
        var hiddenStream=NativeStreams.ReadRoom(new BankedRomReader(hiddenRaw),9,0x100);
        var hiddenEvidence=NativeFootprintEvidence.Analyze(overlapCells,
            hiddenStream.Commands.Select((command,i)=>new NativeObjectBinding(
                new(NativeDomain.Object,6,"primary",i),NativeModelRules.ObjectId(NativeRoomGroup.Overworld,command),command)),
            new[]{macro});
        var hidden=hiddenEvidence.Commands[0];
        check("native-room-replay-guards",Reject(()=>OverlapRemove(new Cell(2,2),mismatch))&&
            NativeRoomReplay.Anchor(NativeRoomReplay.Writes(hiddenEvidence),hidden,
                NativeTreePlacement.CommandMembers(hidden.Binding.Command)[0]) is null);
        check("native-cell-plan-rejection",Reject(()=>NativeCellReplacement.Plan(room,overlay,evidence,new Cell(1,1),9,_=>0,false,Array.Empty<NativeEntity>()))&&
            Reject(()=>NativeCellReplacement.Plan(room,overlay,evidence,new Cell(1,1),9,id=>(byte)(id==4?0:1),true,Array.Empty<NativeEntity>()))&&
            Reject(()=>NativeCellReplacement.Plan(room,overlay,evidence,new Cell(1,1),9,_=>0,true,new[]{new NativeEntity(0,0x11,1)}))&&
            Reject(()=>NativeCellReplacement.Plan(room,overlay,evidence,new Cell(1,1),0xE2,_=>0,true,Array.Empty<NativeEntity>())));
    }
}
