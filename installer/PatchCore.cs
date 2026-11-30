// Based on the shared Korean patch installer layout. Patch data is embedded.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("트릭 × 트릭 한국어 패치")]
[assembly: AssemblyProduct("트릭 × 트릭 한국어 패치")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

internal static class Program {
 internal const string MarkerDir="_TrickTrick_KR_Backup_v1.0.0";
 [STAThread] static int Main(string[] args) {
  AppContext.SetSwitch("Switch.System.IO.UseLegacyPathHandling",false);
  AppContext.SetSwitch("Switch.System.IO.BlockLongPaths",false);
  Console.SetOut(new StreamWriter(Console.OpenStandardOutput(),new UTF8Encoding(false)){AutoFlush=true});
  Console.SetError(new StreamWriter(Console.OpenStandardError(),new UTF8Encoding(false)){AutoFlush=true});
  try {
   if(args.Length!=2 || (args[0]!="/install" && args[0]!="/restore" && args[0]!="/verify")) throw new ArgumentException("설치기 실행 인수가 올바르지 않습니다.");
   PatchEngine.Run(args[1],args[0],delegate(string s){Console.WriteLine(s);});return 0;
  } catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
 }
}
internal static class PatchEngine
{
    internal sealed class Entry
    {
        internal string Path, Original, Patched, PreviousPatched;
        internal bool AddedInRefresh;
        internal Entry(string path, string original, string patched, string previousPatched = null, bool addedInRefresh = false)
        { Path = path; Original = original; Patched = patched; PreviousPatched = previousPatched; AddedInRefresh = addedInRefresh; }
    }
    // Generated from the verified, frozen build 24745098 inputs.
    internal static readonly Entry[] Files = BuildManifest.Files;
    sealed class Locked : IDisposable
    {
        internal Entry Entry; internal FileStream Stream; internal string Before, Snapshot; internal bool Attempted;
        public void Dispose() { Stream.Dispose(); }
    }
    static string Digest(Stream stream)
    {
        stream.Position = 0;
        using (var sha = SHA256.Create()) { string hash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant(); stream.Position = 0; return hash; }
    }
    internal static string Hash(string file) { using (var stream = File.OpenRead(file)) return Digest(stream); }
    static string Inside(string root, string relative)
    {
        string result = Path.GetFullPath(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar)));
        if (!result.StartsWith(root.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("잘못된 패치 경로입니다.");
        // Refuse links inside the target so backup/copy cannot leave the selected folder.
        for (string at = result; at.Length > root.Length; at = Path.GetDirectoryName(at))
            if ((File.Exists(at) || Directory.Exists(at)) && (File.GetAttributes(at) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidOperationException("게임 폴더 안의 연결 경로는 지원하지 않습니다: " + relative);
        return result;
    }
    static void Save(Stream source, string file)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)); source.Position = 0;
        using (var output = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { source.CopyTo(output); output.Flush(true); }
        source.Position = 0;
    }
    static void Replace(Stream destination, string file, string expected)
    {
        using (var input = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            if (Digest(input) != expected) throw new InvalidDataException("설치 데이터 검증에 실패했습니다.");
            destination.Position = 0; destination.SetLength(input.Length); input.CopyTo(destination);
            ((FileStream)destination).Flush(true);
            if (Digest(destination) != expected) throw new IOException("복사 결과가 일치하지 않습니다.");
        }
    }
    static void Extract(string output)
    {
        using (var resource = Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"))
        using (var zip = new ZipArchive(resource, ZipArchiveMode.Read))
        {
            if (zip.Entries.Count != Files.Length) throw new InvalidDataException("내장 패치 구성이 올바르지 않습니다.");
            foreach (Entry file in Files)
            {
                var item = zip.GetEntry(file.Path); if (item == null) throw new InvalidDataException("내장 파일이 없습니다: " + file.Path);
                string destination = Inside(output, file.Path);
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                using (var source = item.Open()) using (var target = File.Create(destination)) source.CopyTo(target);
                if (Hash(destination) != file.Patched) throw new InvalidDataException("내장 패치가 손상되었습니다: " + file.Path);
            }
        }
    }
    static void DeleteOwnedTree(string parent, string directory)
    {
        string full = Path.GetFullPath(directory);
        if (!full.StartsWith(Path.GetFullPath(parent).TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("정리 경로가 잘못되었습니다.");
        if (!Directory.Exists(full)) return;
        foreach (string child in Directory.GetFileSystemEntries(full))
        {
            if ((File.GetAttributes(child) & FileAttributes.ReparsePoint) != 0) throw new IOException("연결 경로는 정리하지 않습니다.");
            if (Directory.Exists(child)) DeleteOwnedTree(full, child); else File.Delete(child);
        }
        Directory.Delete(full);
    }
    internal static void Run(string selected, string mode, Action<string> progress)
    {
        bool restore = mode == "/restore", verify = mode == "/verify";
        if (string.IsNullOrWhiteSpace(selected)) throw new InvalidOperationException("게임 설치 폴더를 선택하세요.");
        string root = Path.GetFullPath(selected.Trim()).TrimEnd('\\');
        if (!Directory.Exists(root) || !File.Exists(Inside(root, "TrickTrick.exe"))) throw new InvalidOperationException("선택한 폴더에 TrickTrick.exe가 없습니다.");
        foreach (var process in Process.GetProcessesByName("TrickTrick")) { process.Dispose(); throw new InvalidOperationException("게임을 종료한 뒤 다시 실행하세요."); }
        progress("지원 버전과 파일 상태를 확인하고 있습니다.");
        string steamApps = Path.GetDirectoryName(Path.GetDirectoryName(root));
        string steamManifest = Path.Combine(steamApps, "appmanifest_4322230.acf");
        if (File.Exists(steamManifest))
        {
            Match build = Regex.Match(File.ReadAllText(steamManifest), "\"buildid\"\\s+\"(\\d+)\"");
            if (!build.Success || build.Groups[1].Value != "24745098") throw new InvalidOperationException("이 설치기는 Steam 빌드 24745098용입니다. 게임 업데이트 후에는 대응 패치를 사용하세요.");
        }
        foreach (Entry guard in BuildManifest.Guards)
            if (!File.Exists(Inside(root, guard.Path)) || Hash(Inside(root, guard.Path)) != guard.Original)
                throw new InvalidOperationException("지원 버전이 아니거나 파일이 변경되었습니다: " + guard.Path + "\r\nSteam 빌드 24745098의 원본 파일이 필요합니다.");
        string backup = Inside(root, Program.MarkerDir);
        string temp = Path.Combine(Path.GetTempPath(), "TrickTrickPatch_" + Guid.NewGuid().ToString("N"));
        var locked = new List<Locked>();
        bool retainTransaction = false;
        try
        {
            foreach (Entry entry in Files)
            {
                string file = Inside(root, entry.Path);
                var item = new Locked { Entry = entry };
                try { item.Stream = new FileStream(file, FileMode.Open, verify ? FileAccess.Read : FileAccess.ReadWrite, FileShare.None); }
                catch (Exception e) { throw new IOException("파일을 열 수 없습니다: " + entry.Path + "\r\n게임과 파일 사용 프로그램을 종료하고 설치 폴더의 쓰기 권한을 확인하세요.", e); }
                locked.Add(item); item.Before = Digest(item.Stream);
                if (item.Before != entry.Original && item.Before != entry.Patched && item.Before != entry.PreviousPatched) throw new InvalidOperationException("알 수 없는 변경을 발견했습니다: " + entry.Path + "\r\nSteam 파일 무결성 검사로 원본을 복구한 뒤 설치하세요.");
            }
            if (verify) { progress("지원 버전 및 패치 대상 " + Files.Length + "개 파일 검사 통과."); return; }
            bool needsChange = locked.Exists(delegate(Locked f) { return f.Before != (restore ? f.Entry.Original : f.Entry.Patched); });
            if (restore && !needsChange) { progress("이미 원본 상태입니다."); return; }
            if (Directory.Exists(backup))
            {
                // Older v1.0.0 packages did not touch the logo asset. Extend their
                // backup only from its still-original, locked on-disk file.
                var missing = new List<Locked>();
                foreach (Locked item in locked)
                {
                    Entry entry = item.Entry;
                    string saved = Inside(backup, entry.Path);
                    if (File.Exists(saved))
                    {
                        if (Hash(saved) != entry.Original)
                            throw new InvalidDataException("원본 백업이 손상되었습니다. 백업을 보존하고 Steam 파일 무결성 검사를 이용하세요.");
                    }
                    else if (entry.AddedInRefresh && item.Before == entry.Original) missing.Add(item);
                    else throw new InvalidDataException("원본 백업이 없거나 손상되었습니다. 백업을 보존하고 Steam 파일 무결성 검사를 이용하세요.");
                }
                foreach (Locked item in missing)
                {
                    string saved = Inside(backup, item.Entry.Path);
                    string pending = saved + ".pending-" + Guid.NewGuid().ToString("N");
                    try
                    {
                        Save(item.Stream, pending);
                        if (Hash(pending) != item.Entry.Original) throw new IOException("추가 원본 백업 검증 실패.");
                        File.Move(pending, saved);
                    }
                    finally { if (File.Exists(pending)) File.Delete(pending); }
                }
            }
            else
            {
                if (restore || locked.Exists(delegate(Locked f) { return f.Before != f.Entry.Original; }))
                    throw new InvalidOperationException("복구에 필요한 원본 백업이 없습니다. Steam 파일 무결성 검사로 원본을 복구한 뒤 설치하세요.");
                string pending = Inside(root, Program.MarkerDir + ".pending-" + Guid.NewGuid().ToString("N"));
                try
                {
                    progress("원본 파일을 백업하고 있습니다.");
                    foreach (Locked item in locked)
                    {
                        string saved = Inside(pending, item.Entry.Path); Save(item.Stream, saved);
                        if (Hash(saved) != item.Entry.Original) throw new IOException("원본 백업 검증 실패.");
                    }
                    File.WriteAllText(Path.Combine(pending, "백업정보.txt"), "트릭 × 트릭 한국어 패치 v1.0.0\r\nSteam build 24745098\r\n이 폴더는 원본 복구에 필요합니다.\r\n", Encoding.UTF8);
                    Directory.Move(pending, backup);
                }
                finally { if (Directory.Exists(pending)) DeleteOwnedTree(root, pending); }
            }
            if (!needsChange) { progress("이미 같은 한국어 패치가 설치되어 있습니다."); return; }
            Directory.CreateDirectory(temp);
            if (!restore) { progress("내장 패치 데이터를 검사하고 있습니다."); Extract(Inside(temp, "payload")); }
            foreach (Locked item in locked)
            {
                item.Snapshot = Inside(temp, "before/" + item.Entry.Path); Save(item.Stream, item.Snapshot);
                if (Hash(item.Snapshot) != item.Before) throw new IOException("작업 직전 상태 백업에 실패했습니다.");
            }
            int written = 0;
            foreach (Locked item in locked)
            {
                string expected = restore ? item.Entry.Original : item.Entry.Patched;
                if (item.Before == expected) continue;
                progress((restore ? "원본 복구 중" : "한국어 패치 설치 중") + " (" + (++written) + "/" + Files.Length + ")");
                item.Attempted = true;
                Replace(item.Stream, Inside(restore ? backup : Inside(temp, "payload"), item.Entry.Path), expected);
                #if TESTING
                if (Environment.GetEnvironmentVariable("TRICKTRICK_TEST_FAIL_AFTER") == written.ToString()) throw new IOException("검증용 복사 실패");
                #endif
            }
            progress(restore ? "원본 복구 완료." : "한국어 패치 설치 완료.");
        }
        catch (Exception failure)
        {
            var rollbackErrors = new List<string>();
            for (int i = locked.Count - 1; i >= 0; --i)
            {
                Locked item = locked[i]; if (!item.Attempted) continue;
                try { Replace(item.Stream, item.Snapshot, item.Before); }
                catch { rollbackErrors.Add(item.Entry.Path); }
            }
            if (rollbackErrors.Count != 0)
            {
                retainTransaction = true;
                throw new IOException(failure.Message + "\r\n자동 되돌리기에 실패한 파일: " + string.Join(", ", rollbackErrors.ToArray()) + "\r\n작업 직전 백업 보존 위치: " + temp, failure);
            }
            throw;
        }
        finally
        {
            foreach (Locked item in locked) item.Dispose();
            if (!retainTransaction && Directory.Exists(temp)) { try { DeleteOwnedTree(Path.GetTempPath(), temp); } catch { /* A temporary cleanup failure must not invalidate a completed install. */ } }
        }
    }
}
