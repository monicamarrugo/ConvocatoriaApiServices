using Convocatoria.Infrastructure.StageResults;
foreach(var path in Directory.GetFiles("tmp/upload-security/fixtures","*.pdf")){
 var bytes=File.ReadAllBytes(path);
 var result=await ApplicantPdfValidator.ValidateAsync(new MemoryStream(bytes),Path.GetFileName(path),bytes.Length,5*1024*1024,default);
 var expected=Path.GetFileName(path)=="valid.pdf";
 if((result.Bytes!=null)!=expected)throw new Exception("Unexpected validation: "+path+" "+result.Error);
 Console.WriteLine("OK "+Path.GetFileName(path));
}
var valid=File.ReadAllBytes("tmp/upload-security/fixtures/valid.pdf");
foreach(var (name,size,max) in new[]{("file.exe",valid.Length,5000000),("file.pdf",valid.Length-1,5000000),("file.pdf",valid.Length,10)}){
 if((await ApplicantPdfValidator.ValidateAsync(new MemoryStream(valid),name,size,max,default)).Bytes!=null)throw new Exception("Metadata or size bypass");
}
Console.WriteLine("OK extension, declared size and real byte limit");

const int maxDocumentBytes = 15 * 1024 * 1024;
var startXref = System.Text.Encoding.ASCII.GetString(valid).LastIndexOf("startxref", StringComparison.Ordinal);
var atLimit = new byte[maxDocumentBytes];
valid.AsSpan(0, startXref).CopyTo(atLimit);
var paddingLength = maxDocumentBytes - valid.Length;
Array.Fill(atLimit, (byte)' ', startXref, paddingLength);
atLimit[startXref] = (byte)'%';
atLimit[startXref + paddingLength - 1] = (byte)'\n';
valid.AsSpan(startXref).CopyTo(atLimit.AsSpan(startXref + paddingLength));
var atLimitResult = await ApplicantPdfValidator.ValidateAsync(new MemoryStream(atLimit), "limit.pdf", atLimit.Length, maxDocumentBytes, default);
if (atLimitResult.Bytes is null) throw new Exception("15 MB PDF rejected: " + atLimitResult.Error);
var overLimit = new byte[maxDocumentBytes + 1];
atLimit.CopyTo(overLimit, 0);
overLimit[^1] = (byte)'\n';
var overLimitResult = await ApplicantPdfValidator.ValidateAsync(new MemoryStream(overLimit), "limit.pdf", overLimit.Length, maxDocumentBytes, default);
if (overLimitResult.Bytes is not null) throw new Exception("PDF above 15 MB accepted.");
Console.WriteLine("OK 15 MB boundary");

foreach (var path in args.SelectMany(folder => Directory.GetFiles(folder, "*.pdf")))
{
    var bytes = File.ReadAllBytes(path);
    var result = await ApplicantPdfValidator.ValidateAsync(new MemoryStream(bytes), Path.GetFileName(path), bytes.Length, maxDocumentBytes, default);
    if (result.Bytes is null || !bytes.SequenceEqual(result.Bytes))
        throw new Exception("Original PDF rejected or changed: " + path + " " + result.Error);
    Console.WriteLine("OK original PDF " + Path.GetFileName(path));
}
