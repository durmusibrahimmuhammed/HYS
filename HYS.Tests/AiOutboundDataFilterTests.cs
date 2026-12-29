using HYS.Security;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace HYS.Tests;

[TestClass]
public sealed class AiOutboundDataFilterTests
{
    [TestMethod]
    public void MasksSecretsContactDetailsAndRecordIdentifiers()
    {
        var result = AiOutboundDataFilter.Filter(
            "Email alice@example.com, phone 0532 123 45 67, TCKN 11111111110, IBAN TR120006100519786457841326, token=abc123, MLZ-101 kodlu malzeme.");

        Assert.IsFalse(result.Text.Contains("alice@example.com", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(result.Text.Contains("0532 123 45 67", StringComparison.Ordinal));
        Assert.IsFalse(result.Text.Contains("11111111110", StringComparison.Ordinal));
        Assert.IsFalse(result.Text.Contains("TR120006100519786457841326", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(result.Text.Contains("abc123", StringComparison.Ordinal));
        Assert.IsFalse(result.Text.Contains("MLZ-101", StringComparison.Ordinal));
        Assert.IsTrue(result.RedactedValueCount >= 6);
    }

    [TestMethod]
    public void MasksPersonalNamesWhenTheyAreAttachedToARecordRole()
    {
        var result = AiOutboundDataFilter.Filter("Müşteri Ayşe Yılmaz'a bilgi ver.");

        Assert.IsFalse(result.Text.Contains("Ayşe Yılmaz", StringComparison.Ordinal));
        StringAssert.Contains(result.Text, "[KISISEL_ISIM]");
    }

    [TestMethod]
    public void LeavesOrdinaryQuestionsUnchanged()
    {
        const string question = "Reçete listesinde kullanılan birimi nasıl değiştiririm?";

        var result = AiOutboundDataFilter.Filter(question);

        Assert.AreEqual(question, result.Text);
        Assert.AreEqual(0, result.RedactedValueCount);
    }
}
