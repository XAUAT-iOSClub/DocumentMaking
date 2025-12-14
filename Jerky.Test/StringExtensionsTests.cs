using Jerky.Extension;

namespace Jerky.Test;

public class StringExtensionsTests
{
    [Test]
    public void RemoveTrailingDigits_ShouldRemoveTrailingDigits_WhenStringEndsWithDigits()
    {
        // Arrange
        string input = "Test123";
        string expected = "Test";

        // Act
        string result = input.RemoveTrailingDigits();

        // Assert
        Assert.That(result, Is.EqualTo(expected));
    }

    [Test]
    public void RemoveTrailingDigits_ShouldReturnSameString_WhenStringDoesNotEndWithDigits()
    {
        // Arrange
        string input = "Test";
        string expected = "Test";

        // Act
        string result = input.RemoveTrailingDigits();

        // Assert
        Assert.That(result, Is.EqualTo(expected));
    }

    [Test]
    public void RemoveTrailingDigits_ShouldReturnEmptyString_WhenInputIsEmpty()
    {
        // Arrange
        string input = string.Empty;
        string expected = string.Empty;

        // Act
        string result = input.RemoveTrailingDigits();

        // Assert
        Assert.That(result, Is.EqualTo(expected));
    }

    [Test]
    public void RemoveTrailingDigits_ShouldReturnEmptyString_WhenInputIsOnlyDigits()
    {
        // Arrange
        string input = "12345";
        string expected = string.Empty;

        // Act
        string result = input.RemoveTrailingDigits();

        // Assert
        Assert.That(result, Is.EqualTo(expected));
    }

    [Test]
    public void RemoveTrailingDigits_ShouldReturnSameString_WhenInputIsOnlyLetters()
    {
        // Arrange
        string input = "TestString";
        string expected = "TestString";

        // Act
        string result = input.RemoveTrailingDigits();

        // Assert
        Assert.That(result, Is.EqualTo(expected));
    }

    [Test]
    public void RemoveTrailingDigits_ShouldOnlyRemoveTrailingDigits_WhenDigitsAreInMiddle()
    {
        // Arrange
        string input = "Test123String456";
        string expected = "Test123String";

        // Act
        string result = input.RemoveTrailingDigits();

        // Assert
        Assert.That(result, Is.EqualTo(expected));
    }

    [Test]
    public void RemoveTrailingDigits_ShouldReturnNull_WhenInputIsNull()
    {
        // Arrange
        string input = null!;
        string expected = null!;

        // Act
        string result = input.RemoveTrailingDigits();

        // Assert
        Assert.That(result, Is.EqualTo(expected));
    }

    [Test]
    public void RemoveTrailingDigits_ShouldHandleSingleDigit_WhenInputEndsWithSingleDigit()
    {
        // Arrange
        string input = "Test1";
        string expected = "Test";

        // Act
        string result = input.RemoveTrailingDigits();

        // Assert
        Assert.That(result, Is.EqualTo(expected));
    }
}