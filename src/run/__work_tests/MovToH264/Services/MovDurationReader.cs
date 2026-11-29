using System.Buffers.Binary;
using System.IO;

namespace MovToH264.Services;

public static class MovDurationReader
{
    public static bool TryRead(string path, out TimeSpan duration)
    {
        duration = default;
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            if (!TryReadTopLevel(stream, stream.Length, allowOpenEndedAtom: true, out duration))
                return false;

            return duration >= TimeSpan.Zero;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    public static bool TryReadComplete(string path, out TimeSpan duration)
    {
        duration = default;
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            if (!TryReadTopLevel(stream, stream.Length, allowOpenEndedAtom: false, out duration))
                return false;

            return duration >= TimeSpan.Zero && stream.Position == stream.Length;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static bool TryReadTopLevel(Stream stream, long limit, bool allowOpenEndedAtom, out TimeSpan duration)
    {
        duration = default;
        bool foundMovieHeader = false;
        while (stream.Position + 8 <= limit)
        {
            if (!TryReadAtom(stream, limit, allowOpenEndedAtom, out long atomEnd, out string atomType))
                return false;

            if (atomType == "moov")
            {
                if (!TryReadMoov(stream, atomEnd, out duration))
                    return false;

                foundMovieHeader = true;
                if (allowOpenEndedAtom)
                    return true;
            }

            stream.Position = atomEnd;
        }

        if (allowOpenEndedAtom)
            return foundMovieHeader;

        return foundMovieHeader && stream.Position == limit;
    }

    private static bool TryReadMoov(Stream stream, long limit, out TimeSpan duration)
    {
        duration = default;
        while (stream.Position + 8 <= limit)
        {
            if (!TryReadAtom(stream, limit, allowOpenEndedAtom: true, out long atomEnd, out string atomType))
                return false;

            if (atomType == "mvhd")
                return TryReadMvhd(stream, atomEnd, out duration);

            stream.Position = atomEnd;
        }

        return false;
    }

    private static bool TryReadMvhd(Stream stream, long limit, out TimeSpan duration)
    {
        duration = default;
        if (stream.Position + 20 > limit)
            return false;

        int version = stream.ReadByte();
        if (version < 0)
            return false;

        stream.Position += 3;
        long timescale;
        long durationUnits;
        if (version == 1)
        {
            if (stream.Position + 28 > limit)
                return false;

            stream.Position += 16;
            timescale = ReadUInt32(stream);
            durationUnits = checked((long)ReadUInt64(stream));
        }
        else
        {
            stream.Position += 8;
            timescale = ReadUInt32(stream);
            durationUnits = ReadUInt32(stream);
        }

        if (timescale <= 0 || durationUnits < 0)
            return false;

        duration = TimeSpan.FromSeconds(durationUnits / (double)timescale);
        return true;
    }

    private static bool TryReadAtom(Stream stream, long limit, bool allowOpenEndedAtom, out long atomEnd, out string atomType)
    {
        atomEnd = 0;
        atomType = string.Empty;
        long atomStart = stream.Position;
        if (atomStart + 8 > limit)
            return false;

        uint size32 = ReadUInt32(stream);
        atomType = ReadType(stream);
        long headerLength = 8;
        long atomSize;
        if (size32 == 1)
        {
            if (stream.Position + 8 > limit)
                return false;

            atomSize = checked((long)ReadUInt64(stream));
            headerLength = 16;
        }
        else if (size32 == 0)
        {
            if (!allowOpenEndedAtom)
                return false;

            atomSize = limit - atomStart;
        }
        else
        {
            atomSize = size32;
        }

        if (atomSize < headerLength)
            return false;

        atomEnd = atomStart + atomSize;
        if (atomEnd < atomStart || atomEnd > limit)
            return false;

        return true;
    }

    private static uint ReadUInt32(Stream stream)
    {
        Span<byte> buffer = stackalloc byte[4];
        stream.ReadExactly(buffer);
        return BinaryPrimitives.ReadUInt32BigEndian(buffer);
    }

    private static ulong ReadUInt64(Stream stream)
    {
        Span<byte> buffer = stackalloc byte[8];
        stream.ReadExactly(buffer);
        return BinaryPrimitives.ReadUInt64BigEndian(buffer);
    }

    private static string ReadType(Stream stream)
    {
        Span<byte> buffer = stackalloc byte[4];
        stream.ReadExactly(buffer);
        return System.Text.Encoding.ASCII.GetString(buffer);
    }
}
