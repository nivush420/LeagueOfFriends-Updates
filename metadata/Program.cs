using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Text.Json;

static JsonElement Files(string dir){
    using var outer=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(dir,"stable.json")));
    using var j=JsonDocument.Parse(outer.RootElement.GetProperty("Payload").GetBytesFromBase64());
    return j.RootElement.GetProperty("Files").Clone();
}
static JsonElement Find(JsonElement files,string path)=>files.EnumerateArray().Single(f=>f.GetProperty("Path").GetString()==path);
static string Hash(byte[] bytes)=>Convert.ToHexStringLower(SHA256.HashData(bytes));
var prior=Files(args.Length>3?args[3]:args[0]);
var expected=Files(args[1]);
foreach(var path in new[]{"release.json","LeagueOfFriends_Data/globalgamemanagers","README-he.md"}){
    var old=Find(prior,path);
    var current=Find(expected,path);
    var c=old.GetProperty("Chunks").EnumerateArray().Single();
    using var packed=File.OpenRead(Path.Combine(args[0],"pack-"+c.GetProperty("Pack").GetString()+".bin"));
    packed.Position=c.GetProperty("Offset").GetInt64();
    byte[] encoded=new byte[c.GetProperty("DownloadBytes").GetInt32()];
    packed.ReadExactly(encoded);
    using var raw=new MemoryStream();
    using(var unzip=new GZipStream(new MemoryStream(encoded),CompressionMode.Decompress))unzip.CopyTo(raw);
    var data=raw.ToArray();
    if(Hash(data)!=old.GetProperty("Sha256").GetString())throw new InvalidDataException(path);
    if(path=="README-he.md"){
        var note="\r\n97.40.43 • עשרה סקינים בעיצוב מחודש, שיפור תנועת הדמויות, צמחייה ברוח ואדוות בנהר. בחדר ההלבשה אפשר לסובב את הדמות עם העכבר.\r\n";
        data=data.Concat(Encoding.UTF8.GetBytes(note)).ToArray();
    }else{
        int index=data.AsSpan().IndexOf("97.40.42"u8);
        if(index<0||index!=data.AsSpan().LastIndexOf("97.40.42"u8))throw new InvalidDataException(path);
        data[index+7]=(byte)'3';
    }
    if(Hash(data)!=current.GetProperty("Sha256").GetString())throw new InvalidDataException(path);
    using var compressed=new MemoryStream();
    using(var gzip=new GZipStream(compressed,CompressionLevel.Fastest,true))gzip.Write(data);
    byte[] result=compressed.ToArray();
    if(result.Length!=current.GetProperty("Chunks")[0].GetProperty("DownloadBytes").GetInt32())throw new InvalidDataException(path);
    Directory.CreateDirectory(args[2]);
    File.WriteAllBytes(Path.Combine(args[2],Hash(data)+".gz"),result);
    Console.WriteLine("Verified "+path);
}
