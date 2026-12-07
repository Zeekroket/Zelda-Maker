using ZeldaMaker.Core;
using System.Text;

internal static class ProjectDocumentTests
{
    public static void Run(Action<string,bool> check)
    {
        string directory=Path.Combine(Path.GetTempPath(),"ZM-ProjectTest-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var room=new RoomId("overworld",0xA2,"primary");
            var id=new PlacementId(Guid.NewGuid());
            var project=new WorkspaceProject("Fixture",new string('A',64),
                new ProjectState(new ProjectId(Guid.NewGuid())),room);
            project.Session.Apply(new PlacementChange(id,null,new Placement(id,
                new AssetId("ladx-us-v1.2/overworld/overlay/04"),room,new Cell(3,4))));
            string source=Path.Combine(directory,"fixture.gbc");
            var doc=ProjectDocumentCodec.Capture(project,source,0x40,3,true);
            var bytes=ProjectDocumentCodec.Encode(doc);
            var decoded=ProjectDocumentCodec.Decode(bytes);
            check("project-document-roundtrip",ProjectDocumentCodec.Encode(decoded).SequenceEqual(bytes)&&
                ProjectDocumentCodec.Restore(decoded).Placements[id]==project.Session.State.Placements[id]&&
                decoded.ProjectId==project.Session.State.Id.Value&&decoded.Page==0x40&&decoded.Grid);
            bool Reject(byte[] data)
            {
                try { _=ProjectDocumentCodec.Decode(data);return false; }
                catch(InvalidDataException) { return true; }
            }
            string json=Encoding.UTF8.GetString(bytes);
            check("project-document-rejection",Reject(Encoding.UTF8.GetBytes(json.Replace("\"schemaVersion\": 1","\"schemaVersion\": 2")))&&
                Reject(Encoding.UTF8.GetBytes(json.Replace("\"schemaVersion\": 1","\"schemaVersion\": 1, \"schemaVersion\": 1")))&&
                Reject(Encoding.UTF8.GetBytes(json.Replace("\"schemaVersion\": 1","\"schemaVersion\": 1, \"unknown\": 0")))&&
                Reject(new byte[ProjectDocumentCodec.MaxBytes+1]));
            string file=Path.Combine(directory,"fixture.zmp");
            string recovery=Path.Combine(directory,"recovery");
            var saved=ProjectFileStore.Save(file,doc,null,recovery);
            project.MarkSaved();
            bool create=File.ReadAllBytes(file).SequenceEqual(bytes)&&!project.HasEdits&&saved.BackupPath is null;
            var updated=doc with {Zoom=4};
            var second=ProjectFileStore.Save(file,updated,saved.File,recovery);
            check("project-file-save-replace",create&&second.BackupPath is not null&&
                File.ReadAllBytes(second.BackupPath).SequenceEqual(bytes)&&
                ProjectFileStore.Open(file).Document.Zoom==4);
            var record=Directory.GetFiles(recovery,"*.json").Single(p=>
                ProjectRecovery.Inspect(recovery,p).Record.PriorDigest is not null);
            var recovered=ProjectRecovery.Inspect(recovery,record);
            check("project-recovery-verification",recovered.Options.Any(o=>o.Label=="Previous verified version"&&o.Document.Zoom==3)&&
                recovered.Options.Any(o=>o.Label=="Current committed candidate"&&o.Document.Zoom==4)&&
                recovered.Record.ProjectId==doc.ProjectId);
            var current=File.ReadAllBytes(file);
            bool conflict=false,exists=false,busy=false;
            try { _=ProjectFileStore.Save(file,doc,saved.File); } catch(IOException) { conflict=true; }
            try { _=ProjectFileStore.Save(file,doc,null); } catch(IOException) { exists=true; }
            using(var held=new FileStream(file+".lock",FileMode.Open,FileAccess.ReadWrite,FileShare.None))
            {
                try { _=ProjectFileStore.Save(file,doc,second.File); } catch(IOException) { busy=true; }
            }
            check("project-file-conflict",conflict&&exists&&busy&&File.ReadAllBytes(file).SequenceEqual(current));
        }
        finally { Directory.Delete(directory,true); }
    }
}
