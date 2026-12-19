namespace CSharpV.Adpt.Pattern.Test;

using System.IO;

internal sealed class NonSeekableStream(byte[] buffer) : MemoryStream(buffer)
{
    public override bool CanSeek => false;
}
