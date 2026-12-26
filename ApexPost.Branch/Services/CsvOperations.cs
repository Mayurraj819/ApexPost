using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.VisualBasic.FileIO;
namespace ApexPost.Branch;
public static class CsvOperations
{
    public const int MaximumRows = 500;
    public static readonly string[] Header = ["trackingNumber","recipientName","recipientPhone","address","city","weightKg"];
    public static List<CsvRow> Parse(Stream stream)
    {
        using var parser = new TextFieldParser(stream) { TextFieldType = FieldType.Delimited, HasFieldsEnclosedInQuotes = true, TrimWhiteSpace = true };
        parser.SetDelimiters(",");
        var header = parser.ReadFields();
        if (header is null || !header.SequenceEqual(Header,StringComparer.OrdinalIgnoreCase))
            throw new DeviceOperationException("CSV header must be: " + string.Join(",",Header));
        List<CsvRow> rows = []; HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
        int line=1;
        while (!parser.EndOfData)
        {
            line++;
            if(rows.Count>=MaximumRows) throw new DeviceOperationException($"CSV exceeds {MaximumRows} rows.");
            string[]? f;
            try { f=parser.ReadFields(); }
            catch(MalformedLineException) { rows.Add(new(line,null,"Malformed CSV quoting")); continue; }
            if(f is null || f.Length!=6) { rows.Add(new(line,null,"Expected six columns")); continue; }
            var request=new CreateShipmentRequest { TrackingNumber=TrackingRules.Normalize(f[0]),RecipientName=f[1],RecipientPhone=f[2],Address=f[3],City=f[4] };
            List<string> errors=[];
            if(!TrackingRules.IsValid(request.TrackingNumber)) errors.Add("Tracking number must be APX- and eight digits");
            if(string.IsNullOrWhiteSpace(f[1]) || f[1].Length>120) errors.Add("Recipient name required (max 120)");
            if(!Regex.IsMatch(f[2],@"\A\+?[1-9][0-9]{6,14}\z",RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(100))) errors.Add("Invalid phone");
            if(string.IsNullOrWhiteSpace(f[3]) || f[3].Length>300) errors.Add("Address required (max 300)");
            if(string.IsNullOrWhiteSpace(f[4]) || f[4].Length>120) errors.Add("City required (max 120)");
            if(!double.TryParse(f[5],NumberStyles.Float,CultureInfo.InvariantCulture,out var weight) || !double.IsFinite(weight) || weight<.1 || weight>70) errors.Add("Weight must be 0.1–70 kg");
            request.WeightKg=weight;
            if(errors.Count==0 && !seen.Add(request.TrackingNumber)) errors.Add("Duplicate tracking number in file");
            rows.Add(new(line,request,string.Join("; ",errors)));
        }
        return rows;
    }
    public static string Escape(string? value)
    {
        var s=value??"";
        // Prevent spreadsheet formula interpretation on opening a CSV.
        if(s.Length>0 && "=+-@\t\r".Contains(s[0])) s="'"+s;
        return "\"" + s.Replace("\"","\"\"") + "\"";
    }
}
