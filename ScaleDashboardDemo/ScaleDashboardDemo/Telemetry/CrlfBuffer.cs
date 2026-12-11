namespace ScaleDashboardDemo.Telemetry;

public sealed class CrlfBuffer
{
    private readonly byte[] frame = new byte[TelemetryOptions.MaximumFrameBytes];
    private int length;
    private bool previousCr;
    private bool overflow;

    // A complete oversized record has no payload. Its partial bytes are never passed to the parser.
    public bool Push(byte next, out byte[]? payload)
    {
        payload = null;
        var complete = previousCr && next == 10;
        previousCr = next == 13;
        if (length < frame.Length)
            frame[length++] = next;
        else
            overflow = true;

        if (!complete)
            return false;
        if (!overflow)
            payload = frame[..length];
        length = 0;
        overflow = false;
        return true;
    }
}
