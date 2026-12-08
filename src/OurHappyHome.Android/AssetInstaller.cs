using Android.Content;
using Android.Content.Res;

namespace OurHappyHome.Droid;

/// <summary>
/// ThreeNet loads glTF models and the audio mixer loads MP3s from real files, but APK assets are
/// compressed entries inside the package. On first launch (and after every update) the models and voice
/// lines are copied once into private app storage, which then serves as <see cref="AppPlatform.ContentRoot"/>.
/// </summary>
internal static class AssetInstaller
{
    private static readonly string[] Folders = ["Models", "Voice"];

    public static string Install(Context context)
    {
        string root = Path.Combine(context.FilesDir!.AbsolutePath, "content");
        string stamp = Path.Combine(root, "installed.txt");
        string version = PackageStamp(context);
        if (File.Exists(stamp) && File.ReadAllText(stamp) == version)
        {
            return root;
        }

        AssetManager assets = context.Assets!;
        foreach (string folder in Folders)
        {
            string target = Path.Combine(root, "Assets", folder);
            if (Directory.Exists(target))
            {
                Directory.Delete(target, recursive: true);
            }

            Copy(assets, folder, target);
        }

        File.WriteAllText(stamp, version);
        return root;
    }

    private static void Copy(AssetManager assets, string assetPath, string target)
    {
        string[] entries = assets.List(assetPath) ?? [];
        Directory.CreateDirectory(target);
        foreach (string entry in entries)
        {
            string child = assetPath + "/" + entry;
            string[] grandChildren = assets.List(child) ?? [];
            if (grandChildren.Length > 0)
            {
                Copy(assets, child, Path.Combine(target, entry));
                continue;
            }

            using Stream input = assets.Open(child);
            using FileStream output = File.Create(Path.Combine(target, entry));
            input.CopyTo(output);
        }
    }

    /// <summary>Changes whenever a new build is installed, so updated models are unpacked again.</summary>
    private static string PackageStamp(Context context)
    {
        try
        {
            var info = context.PackageManager!.GetPackageInfo(context.PackageName!, 0)!;
            return $"{info.LongVersionCode}:{info.LastUpdateTime}";
        }
        catch (Exception)
        {
            return Guid.NewGuid().ToString();
        }
    }
}
