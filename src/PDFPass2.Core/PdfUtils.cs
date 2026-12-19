using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using iText.IO.Font;
using iText.Kernel.Exceptions;
using iText.Kernel.Font;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas;
using iText.Kernel.Pdf.Extgstate;

namespace PDFPass2.Pdf;

public sealed class PdfUtils(IPdfFileSystem fileSystem)
{
    private readonly IPdfFileSystem _fileSystem = fileSystem ?? throw new ArgumentNullException(nameof(fileSystem));
    private const float DefaultWatermarkOpacity = 0.2f;

    // List of characters to be used in random passwords
    private const string PwChars = "abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789#@&#@&#@&#@&";

    public static WriterProperties CreateLockWriterProperties(string? userPassword, string? ownerPassword,
        int permissions, int lockFlags)
    {
        var user = userPassword is null ? null : Encoding.UTF8.GetBytes(userPassword);
        var owner = string.IsNullOrEmpty(ownerPassword) ? user : Encoding.UTF8.GetBytes(ownerPassword);
        return new WriterProperties().SetStandardEncryption(user, owner, permissions, lockFlags);
    }

    public static PdfLockStatus GetLockStatus(string pdfFilePath) => Inspect(pdfFilePath, false).Status;

    public static (PdfLockStatus Status, byte[]? Fingerprint) InspectForLock(string pdfFilePath) =>
        Inspect(pdfFilePath, true);

    private static (PdfLockStatus Status, byte[]? Fingerprint) Inspect(string pdfFilePath, bool fingerprint)
    {
        PdfReader? pdfReader = null;
        try
        {
            pdfReader = new PdfReader(pdfFilePath);
            using var pdfDocument = new PdfDocument(pdfReader);
            return (pdfReader.IsEncrypted() ? PdfLockStatus.LockedWithoutOpenPassword : PdfLockStatus.Unlocked,
                fingerprint ? Fingerprint(pdfReader) : null);
        }
        catch (BadPasswordException)
        {
            // The reader keeps its open source after a password-less open fails.
            return (PdfLockStatus.OpenPasswordRequired,
                fingerprint && pdfReader is not null ? Fingerprint(pdfReader) : null);
        }
        finally
        {
            pdfReader?.Close();
        }
    }

    private static byte[] Fingerprint(PdfReader reader)
    {
        var file = reader.GetSafeFile();
        try
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            file.Seek(0);
            var buffer = new byte[65536];
            int count;
            while ((count = file.Read(buffer)) > 0)
                hash.AppendData(buffer, 0, count);
            return hash.GetHashAndReset();
        }
        finally
        {
            file.Close();
        }
    }

    private static void VerifyFingerprint(PdfReader reader, byte[]? expectedFingerprint)
    {
        if (expectedFingerprint is not null && !Fingerprint(reader).AsSpan().SequenceEqual(expectedFingerprint))
            throw new PdfSourceChangedException();
    }

    public bool AreEquivalentPaths(string input, string output) => _fileSystem.AreEquivalentPaths(input, output);

    public static bool IsPasswordCorrect(string pdfFilePath, string password)
    {
        try
        {
            var pwdBytes = Encoding.UTF8.GetBytes(password);
            using var pdfReader = new PdfReader(pdfFilePath, new ReaderProperties().SetPassword(pwdBytes));
            using var pdfDocument = new PdfDocument(pdfReader);
            return true;
        }
        catch (BadPasswordException)
        {
            return false;
        }
    }


    public static bool IsPasswordWithFullPermissions(string pdfFilePath, string password)
    {
        var passwordBytes = Encoding.UTF8.GetBytes(password);
        var readerProps = new ReaderProperties();
        readerProps.SetPassword(passwordBytes);

        using var pdfReader = new PdfReader(pdfFilePath, readerProps);
        using var pdfDocument = new PdfDocument(pdfReader);
        return pdfReader.IsOpenedWithFullPermission();
    }

    public static (bool Correct, bool FullPermissions) CheckInspectedPassword(string path, string password,
        byte[] expectedFingerprint)
    {
        using var reader = new PdfReader(path, new ReaderProperties().SetPassword(Encoding.UTF8.GetBytes(password)));
        VerifyFingerprint(reader, expectedFingerprint);
        try
        {
            using var document = new PdfDocument(reader);
            VerifyFingerprint(reader, expectedFingerprint);
            return (true, reader.IsOpenedWithFullPermission());
        }
        catch (BadPasswordException)
        {
            VerifyFingerprint(reader, expectedFingerprint);
            return (false, false);
        }
    }

    public void WriteLockedPdf(string inputFileName, string outputFileName, WriterProperties writerProperties,
        string? watermarkText, float? watermarkOpacity = null, bool overwrite = true, byte[]? expectedFingerprint = null)
    {
        WritePdf(inputFileName, outputFileName, overwrite, writerProperties, null, watermarkText, watermarkOpacity,
            expectedFingerprint: expectedFingerprint);
    }

    public void WriteUnlockedPdf(string inputFileName, string outputFileName, string readPassword,
        bool overwrite = true, byte[]? expectedFingerprint = null)
    {
        WritePdf(inputFileName, outputFileName, overwrite, new WriterProperties(), readPassword, null,
            null, expectedFingerprint: expectedFingerprint);
    }

    public void WriteRecoveredPdf(string inputFileName, string outputFileName, string openPassword,
        bool overwrite = true) => WriteRecoveredPdf(inputFileName, outputFileName, openPassword, overwrite, null);

    public void WriteRecoveredPdf(string inputFileName, string outputFileName, string openPassword,
        bool overwrite, byte[]? expectedFingerprint)
    {
        WritePdf(inputFileName, outputFileName, overwrite, new WriterProperties(), openPassword, null,
            null, allowRestrictedAccess: true, expectedFingerprint: expectedFingerprint);
    }

    public void WriteWatermarkedPdf(string inputFileName, string outputFileName, string watermarkText,
        float? watermarkOpacity, bool overwrite)
    {
        WritePdf(inputFileName, outputFileName, overwrite, new WriterProperties(), null, watermarkText,
            watermarkOpacity);
    }

    private void WritePdf(string inputFileName, string outputFileName, bool overwrite,
        WriterProperties writerProperties, string? password, string? watermarkText, float? watermarkOpacity,
        bool allowRestrictedAccess = false, byte[]? expectedFingerprint = null)
    {
        var input = Path.GetFullPath(inputFileName);
        var requestedOutput = Path.GetFullPath(outputFileName);

        var readerProperties = new ReaderProperties().SetPassword(password is null ? null : Encoding.UTF8.GetBytes(password));
        using var inputReader = new PdfReader(input, readerProperties);
        VerifyFingerprint(inputReader, expectedFingerprint);
        using (var inputDocument = new PdfDocument(inputReader))
        {
            // Keep the source open through publication, including when a path alias points to it.
            inputDocument.SetCloseReader(false);
            if (password is not null && !inputReader.IsEncrypted())
            {
                throw new PdfInputException("The input PDF is unlocked. Provide a locked PDF to unlock.");
            }

            if (password is null && inputReader.IsEncrypted())
            {
                throw new PdfInputException("The input PDF is locked. Unlock it before locking or watermarking it.");
            }

            if (!allowRestrictedAccess && !inputReader.IsOpenedWithFullPermission())
            {
                throw new BadPasswordException(BadPasswordException.PdfReaderNotOpenedWithOwnerPassword);
            }
        }

        var output = _fileSystem.GetPublicationPath(requestedOutput);
        VerifySeparatePaths();

        // Stamping needs its own reader. This view uses the original open file and leaves it open when closed.
        using var reader = new PdfReader(inputReader.GetSafeFile().CreateSourceView(), readerProperties);
        if (allowRestrictedAccess)
        {
            reader.SetUnethicalReading(true);
        }
        _fileSystem.WriteStaged(output, overwrite, stream =>
        {
            using var writer = new PdfWriter(stream, writerProperties);
            using (var document = new PdfDocument(reader, writer))
                StampPdf(document, watermarkText, watermarkOpacity ?? DefaultWatermarkOpacity);
            VerifyFingerprint(inputReader, expectedFingerprint);
            if (expectedFingerprint is not null)
                VerifySeparatePaths();
        });

        void VerifySeparatePaths()
        {
            if (AreEquivalentPaths(input, output))
                throw new PdfInputException("Input and output must be different paths.");
        }
    }

    private static void StampPdf(PdfDocument document, string? watermarkText, float watermarkOpacity)
    {
        if (!string.IsNullOrEmpty(watermarkText))
        {
            using var fontResource = typeof(PdfUtils).Assembly.GetManifestResourceStream("NotoSans-Regular.ttf")
                ?? throw new InvalidOperationException("The embedded watermark font is missing.");
            var fontBytes = new byte[checked((int)fontResource.Length)];
            fontResource.ReadExactly(fontBytes);
            var font = PdfFontFactory.CreateFont(fontBytes, PdfEncodings.IDENTITY_H,
                PdfFontFactory.EmbeddingStrategy.FORCE_EMBEDDED);
            for (var i = 1; i <= document.GetNumberOfPages(); i++)
            {
                AddWatermark(document.GetPage(i), font, watermarkText, watermarkOpacity);
            }
        }
    }

    public static string GenerateRandomPassword(int pwLengthMin, int pwLengthMax)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(pwLengthMin);
        ArgumentOutOfRangeException.ThrowIfLessThan(pwLengthMax, pwLengthMin);

        // Shift the range down to make the maximum inclusive without overflowing.
        var length = RandomNumberGenerator.GetInt32(pwLengthMin - 1, pwLengthMax) + 1;
        return RandomNumberGenerator.GetString(PwChars, length);
    }

    private static void AddWatermark(PdfPage page, PdfFont font, string watermark, float opacity)
    {
        var unitTextWidth = font.GetWidth(watermark, 1f);
        if (unitTextWidth <= 0)
        {
            return;
        }

        var box = page.GetCropBox();
        var width = box.GetWidth();
        var height = box.GetHeight();
        var diagonal = MathF.Sqrt(width * width + height * height);
        var textWidth = diagonal * 0.7f;
        var fontSize = textWidth / unitTextWidth;

        // Map the displayed bottom-left to top-right direction back to PDF page coordinates.
        var (dx, dy) = page.GetRotation() switch
        {
            90 => (-width, height),
            180 => (-width, -height),
            270 => (width, -height),
            _ => (width, height)
        };
        var cos = dx / diagonal;
        var sin = dy / diagonal;
        var textMidHeight = (font.GetAscent(watermark, fontSize) + font.GetDescent(watermark, fontSize)) / 2f;
        var x = box.GetLeft() + width / 2f - cos * textWidth / 2f + sin * textMidHeight;
        var y = box.GetBottom() + height / 2f - sin * textWidth / 2f - cos * textMidHeight;

        var canvas = new PdfCanvas(page, wrapOldContent: true);
        canvas.SaveState()
            .SetExtGState(new PdfExtGState().SetFillOpacity(opacity))
            .BeginText()
            .SetFontAndSize(font, fontSize)
            .SetTextMatrix(cos, sin, -sin, cos, x, y)
            .ShowText(watermark)
            .EndText()
            .RestoreState();
        canvas.Release();
    }
}

public sealed class PdfInputException(string message) : Exception(message);

public sealed class PdfSourceChangedException() : IOException("The source PDF changed after inspection.");

public enum PdfLockStatus
{
    Unlocked,
    LockedWithoutOpenPassword,
    OpenPasswordRequired
}
