namespace Project.Comm;

public interface ISignalValueCodec
{
    double ToPhysical(CodecModel codecModel, byte[] srcData);
    ulong ToRaw(CodecModel codecModel, byte[] srcData);
    byte[] PackSignals(CodecModel codecModel, double physical, byte[] srcPack);
}
