using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;

namespace xmle.Utils;

public static class CsvUtils
{
    public static List<Dictionary<string, string>> ReadAllRecords(string csvFilePath)
    {
        var filePath = FileUtil.GetFullPath(csvFilePath);
        var output = new List<Dictionary<string, string>>();

        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            Quote = '"',
            TrimOptions = TrimOptions.None
        };

        using (var reader = new CsvReader(new StreamReader(filePath), config))
        {
            reader.Read();
            reader.ReadHeader();

            if (reader.HeaderRecord is null) throw new Exception("No csv header found");

            while (reader.Read())
            {
                var dict = new Dictionary<string, string>();
                foreach (var header in reader.HeaderRecord)
                {
                    dict[header] = reader.GetField(header) ?? "";
                }
                output.Add(dict);
            }

            return output;
        }

    }
}