using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Moq;
using Zameel.Application.Common;
using Zameel.Infrastructure.Services;

namespace Zameel.UnitTests.Services;

public class FileStorageServiceTests : IDisposable
{
    private readonly string _tempWebRoot;
    private readonly Mock<IWebHostEnvironment> _mockEnvironment;

    public FileStorageServiceTests()
    {
        _tempWebRoot = Path.Combine(Path.GetTempPath(), "ZameelTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempWebRoot);

        _mockEnvironment = new Mock<IWebHostEnvironment>();
        _mockEnvironment.Setup(e => e.WebRootPath).Returns(_tempWebRoot);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempWebRoot))
        {
            try { Directory.Delete(_tempWebRoot, true); } catch { }
        }
    }

    [Fact]
    public async Task SaveFileAsync_ValidJpegImage_SavesSuccessfully()
    {
        // Arrange
        var service = new FileStorageService(_mockEnvironment.Object);
        // Valid JPEG header: FF D8 FF E0
        var jpegBytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01 };
        using var stream = new MemoryStream(jpegBytes);

        // Act
        var result = await service.SaveFileAsync(stream, "photo.jpg", "listings");

        // Assert
        result.isSuccess.Should().BeTrue();
        result.data.Should().StartWith("/uploads/listings/");
        result.data.Should().EndWith(".jpg");
    }

    [Fact]
    public async Task SaveFileAsync_FakeImageExtension_ReturnsFailure()
    {
        // Arrange
        var service = new FileStorageService(_mockEnvironment.Object);
        // Plain text fake payload renamed to .jpg
        var fakeBytes = System.Text.Encoding.UTF8.GetBytes("MZ executable header or plain malicious script");
        using var stream = new MemoryStream(fakeBytes);

        // Act
        var result = await service.SaveFileAsync(stream, "payload.jpg", "listings");

        // Assert
        result.isSuccess.Should().BeFalse();
        result.message.Should().Be(AppMessages.InvalidImageFormat);
    }

    [Fact]
    public async Task SaveFileAsync_DisallowedExtension_ReturnsFailure()
    {
        // Arrange
        var service = new FileStorageService(_mockEnvironment.Object);
        var bytes = new byte[] { 0x01, 0x02, 0x03, 0x04 };
        using var stream = new MemoryStream(bytes);

        // Act
        var result = await service.SaveFileAsync(stream, "script.exe", "listings");

        // Assert
        result.isSuccess.Should().BeFalse();
        result.message.Should().Be(AppMessages.InvalidImageFormat);
    }
}
