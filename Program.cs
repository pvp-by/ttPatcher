using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using AssetsTools.NET;
using AssetsTools.NET.Extra;

class Program
{
    [STAThread]
    static int Main()
    {
        void Log(string s) => Console.WriteLine(s);

        Application.EnableVisualStyles();
        Log("ttPatcher: start");

        string assetsPath;
        using (var dlg = new OpenFileDialog())
        {
            dlg.Title = "Select globalgamemanagers";
            dlg.Filter = "globalgamemanagers|globalgamemanagers|All files|*.*";
            dlg.CheckFileExists = true;
            dlg.Multiselect = false;

            Log("Select file...");
            if (dlg.ShowDialog() != DialogResult.OK)
            {
                Log("Canceled.");
                return 0;
            }

            assetsPath = dlg.FileName;
        }

        Log("File: " + assetsPath);

        if (!File.Exists(assetsPath))
        {
            Log("ERROR: file not found.");
            MessageBox.Show("File not found.");
            return 2;
        }

        // Backup immediately
        string backupPath = assetsPath + ".bck";
        try
        {
            Log("Creating backup...");
            File.Copy(assetsPath, backupPath, true);
            Log("Backup: " + backupPath);
        }
        catch (Exception ex)
        {
            Log("ERROR: backup failed: " + ex.Message);
            MessageBox.Show("Failed to create backup (.bck).");
            return 3;
        }

        string tmpPath = assetsPath + ".tmp";
        string? classdataTmp = null;

        AssetsManager? manager = null;
        AssetsFileInstance? afileInst = null;

        try
        {
            // Extract embedded classdata.tpk to temp file
            Log("Extracting class database...");
            classdataTmp = ExtractEmbeddedClassData();
            Log("Classdata temp: " + classdataTmp);

            manager = new AssetsManager();
            manager.LoadClassPackage(classdataTmp);

            Log("Loading assets file...");
            afileInst = manager.LoadAssetsFile(assetsPath, false);
            var afile = afileInst.file;

            string unityVer = afile.Metadata.UnityVersion;
            Log("UnityVersion: " + unityVer);

            Log("Loading class database...");
            try
            {
                manager.LoadClassDatabaseFromPackage(unityVer);
            }
            catch
            {
                manager.LoadClassDatabaseFromPackage("2018.4.0f1");
            }

            Log("Searching PlayerSettings...");
            var psInfos = afile.GetAssetsOfType(AssetClassID.PlayerSettings);

            if (psInfos == null || psInfos.Count == 0)
            {
                Log("ERROR: PlayerSettings not found.");
                MessageBox.Show("PlayerSettings not found.");
                return 5;
            }

            Log("PlayerSettings objects: " + psInfos.Count);

            bool patched = false;

            for (int i = 0; i < psInfos.Count; i++)
            {
                var psInfo = psInfos[i];
                Log($"Reading PlayerSettings #{i + 1} (pathId={psInfo.PathId})...");

                var psBase = manager.GetBaseField(afileInst, psInfo);
                var field = psBase["displayResolutionDialog"];

                if (field == null)
                {
                    Log("Field displayResolutionDialog not found in this object.");
                    continue;
                }

                Log("Current displayResolutionDialog: " + field.AsInt);
                field.AsInt = 0;

                psInfo.SetNewData(psBase);
                patched = true;

                Log("Patched displayResolutionDialog -> 0");
            }

            if (!patched)
            {
                Log("ERROR: displayResolutionDialog not found.");
                MessageBox.Show("displayResolutionDialog not found.");
                return 6;
            }

            Log("Writing temp file...");
            using (var writer = new AssetsFileWriter(tmpPath))
            {
                afile.Write(writer);
            }
            Log("Temp written: " + tmpPath);

            Log("Releasing file handles...");
            try { manager.UnloadAssetsFile(afileInst); } catch { }
            afileInst = null;

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            Log("Replacing original...");

            Exception? last = null;
            for (int attempt = 1; attempt <= 30; attempt++)
            {
                try
                {
                    File.Copy(tmpPath, assetsPath, true);
                    File.Delete(tmpPath);
                    last = null;
                    Log("Replaced.");
                    break;
                }
                catch (IOException ex)
                {
                    last = ex;
                    Log($"Locked (try {attempt}/30). Retrying...");
                    Thread.Sleep(150);
                }
            }

            if (last != null)
                throw last;

            MessageBox.Show("Done.");
            Log("Done.");
            return 0;
        }
        catch (Exception ex)
        {
            try { if (File.Exists(tmpPath)) File.Delete(tmpPath); } catch { }
            Log("ERROR: " + ex);
            MessageBox.Show("Failed: " + ex.Message);
            return 10;
        }
        finally
        {
            try { if (afileInst != null) manager?.UnloadAssetsFile(afileInst); } catch { }

            if (classdataTmp != null)
            {
                try { File.Delete(classdataTmp); } catch { }
            }

            Log("ttPatcher: exit");
        }
    }

    static string ExtractEmbeddedClassData()
    {
        var asm = Assembly.GetExecutingAssembly();

        // find resource name ending with "classdata.tpk"
        string? resName = null;
        foreach (var n in asm.GetManifestResourceNames())
        {
            if (n.EndsWith("classdata.tpk", StringComparison.OrdinalIgnoreCase))
            {
                resName = n;
                break;
            }
        }

        if (resName == null)
            throw new Exception("Embedded classdata.tpk not found.");

        string outPath = Path.Combine(Path.GetTempPath(), $"ttPatcher_classdata_{Guid.NewGuid():N}.tpk");

        using var inStream = asm.GetManifestResourceStream(resName)!;
        using var outStream = File.Create(outPath);
        inStream.CopyTo(outStream);

        return outPath;
    }
}
