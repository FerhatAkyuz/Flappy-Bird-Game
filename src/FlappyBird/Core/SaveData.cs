using System;
using System.IO;
using System.Text.Json;

namespace FlappyBird.Core;

/// <summary>Kalıcı veriler: rekorlar, istatistikler ve ayarlar (%APPDATA%\FlappyBird\save.json).</summary>
internal sealed class SaveData
{
    public int BestClassic { get; set; }
    public int BestHard { get; set; }
    public int GamesPlayed { get; set; }
    public int TotalPipes { get; set; }
    public int MedalsBronze { get; set; }
    public int MedalsSilver { get; set; }
    public int MedalsGold { get; set; }
    public int MedalsPlatinum { get; set; }

    public bool Muted { get; set; }
    public bool Fullscreen { get; set; }
    public bool HardMode { get; set; }
    /// <summary>-1 = rastgele, 0 = sarı, 1 = mavi, 2 = kırmızı.</summary>
    public int Skin { get; set; } = -1;
    /// <summary>-1 = rastgele, 0 = gündüz, 1 = gece.</summary>
    public int Theme { get; set; } = -1;

    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static string FilePath
    {
        get
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FlappyBird");
            return Path.Combine(dir, "save.json");
        }
    }

    public static SaveData Load()
    {
        try
        {
            string path = FilePath;
            if (File.Exists(path))
            {
                var data = JsonSerializer.Deserialize<SaveData>(File.ReadAllText(path), Options);
                if (data != null)
                {
                    data.Sanitize();
                    return data;
                }
            }
        }
        catch
        {
            // Bozuk kayıt dosyası oyunu durdurmamalı.
        }
        return new SaveData();
    }

    public void Save()
    {
        try
        {
            string path = FilePath;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(this, Options));
            // Önce geçici dosyaya yaz, sonra değiştir: yazma sırasında kapanırsa kayıt bozulmaz.
            File.Move(temp, path, overwrite: true);
        }
        catch
        {
            // Kayıt yazılamazsa (salt okunur disk vb.) oyun devam eder.
        }
    }

    private void Sanitize()
    {
        BestClassic = Math.Max(0, BestClassic);
        BestHard = Math.Max(0, BestHard);
        if (Skin < -1 || Skin > 2) Skin = -1;
        if (Theme < -1 || Theme > 1) Theme = -1;
    }
}
