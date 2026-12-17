using System.IO;

namespace CampusRepair.Data;

public static class DatabasePaths
{
    public static string DataDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CampusRepair");

    public static string FilePath => Path.Combine(DataDirectory, "campus_repair.db");
}
