using ZeldaMaker.Core;

internal static class ExternalEmulatorTests
{
    public static void Run(Action<string,bool> check)
    {
        string directory=Path.Combine(Path.GetTempPath(),"ZM-EmulatorTest-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            string exe=Path.Combine(directory,"Fixture emulator.exe");
            File.WriteAllBytes(exe,new byte[]{77,90,1,2});
            var config=ExternalEmulator.Configure(exe);
            string root=Path.Combine(directory,"state");
            string other=Path.Combine(directory,"other");
            ExternalEmulator.Save(root,config);
            check("emulator-local-settings",ExternalEmulator.Load(root)==config&&
                ExternalEmulator.Load(other) is null&&config.Sha256.Length==64);
            string rom=Path.Combine(directory,"ROM with spaces.gbc");
            File.WriteAllBytes(rom,new byte[1048576]);
            var candidate=ExternalEmulator.CaptureCandidate(rom);
            var info=ExternalEmulator.Prepare(config,candidate);
            check("emulator-safe-arguments",!info.UseShellExecute&&info.FileName==exe&&
                info.ArgumentList.Count==1&&info.ArgumentList[0]==rom&&info.Arguments.Length==0&&
                info.WorkingDirectory==directory);
            bool Reject(Action action)
            {try{action();return false;}catch(IOException){return true;}catch(InvalidDataException){return true;}}
            File.WriteAllBytes(exe,new byte[]{77,90,3,4});
            bool changedExe=Reject(()=>ExternalEmulator.Prepare(config,candidate));
            var changed=ExternalEmulator.Configure(exe);
            ExternalEmulator.Save(root,changed);
            using(var file=new FileStream(rom,FileMode.Open,FileAccess.Write,FileShare.None))
                file.WriteByte(1);
            check("emulator-changed-input-rejection",changedExe&&
                Reject(()=>ExternalEmulator.Prepare(changed,candidate))&&
                ExternalEmulator.Load(root)==changed&&File.Exists(rom));
        }
        finally {Directory.Delete(directory,true);}
    }
}
