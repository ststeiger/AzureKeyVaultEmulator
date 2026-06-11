
namespace GeekTools
{

    // https://developer.mozilla.org/en-US/docs/Web/HTTP/Headers/Accept-Encoding
    // https://docs.microsoft.com/en-us/aspnet/core/performance/response-compression?view=aspnetcore-6.0

    public class GzipCompressionProvider
        : Microsoft.AspNetCore.ResponseCompression.ICompressionProvider
    {
        public string EncodingName
        {
            get { return "gzip"; }
        }


        public bool SupportsFlush
        {
            get { return true; }
        }



        public System.IO.Stream CreateStream(System.IO.Stream outputStream)
        {
            return new System.IO.Compression.GZipStream(
                stream: outputStream,
                compressionLevel: System.IO.Compression.CompressionLevel.Optimal,
                leaveOpen: false
                // mode: CompressionMode.Compress,
                // bufferSize: 65520,
                // quality: CompressionLevel.Optimal
            ); // very costly, may not be appropriate for a web server
        }

    }


    public class DeflateCompressionProvider
        : Microsoft.AspNetCore.ResponseCompression.ICompressionProvider
    {
        public string EncodingName
        {
            get { return "deflate"; }
        }


        public bool SupportsFlush
        {
            get { return true; }
        }



        public System.IO.Stream CreateStream(System.IO.Stream outputStream)
        {
            return new System.IO.Compression.DeflateStream(
                stream: outputStream,
                compressionLevel: System.IO.Compression.CompressionLevel.Optimal,
                leaveOpen: false
                // mode: CompressionMode.Compress,
                // bufferSize: 65520,
                // quality: CompressionLevel.Optimal
            ); // very costly, may not be appropriate for a web server
        }

    }


    // https://www.meziantou.net/use-brotli-compression-with-asp-net-core.htm
    public class BrotliCompressionProvider 
        : Microsoft.AspNetCore.ResponseCompression.ICompressionProvider
    {


        public string EncodingName
        {
            get { return "br"; }
        }


        public bool SupportsFlush
        {
            get { return true; }
        }


        public System.IO.Stream CreateStream(System.IO.Stream outputStream)
        {
            return new System.IO.Compression.BrotliStream(
                stream: outputStream,
                compressionLevel: System.IO.Compression.CompressionLevel.Optimal,
                leaveOpen: false
                // mode: CompressionMode.Compress,
                // bufferSize: 65520,
                // quality: CompressionLevel.Optimal
            ); // very costly, may not be appropriate for a web server
        }


    }


}
