using System.Text;
using Sehatak.Application.Modules.Drug;
using Sehatak.Core.Enums;
using Sehatak.Core.Exceptions;

namespace Sehatak.Tests;

public class DrugCsvTests
{
    private static Task<List<DrugCsvRow>> Read(string text) => DrugCsv.ReadAsync(new MemoryStream(Encoding.UTF8.GetBytes(text)));

    [Fact]
    public async Task Reads_our_own_columns()
    {
        var rows = await Read("\uFEFFtrade_name_ar,trade_name_en,generic_name,form,strength,manufacturer\nبنادول,Panadol,Paracetamol,أقراص,500 mg,\"GSK, UK\"\n");
        Assert.Equal(new DrugCsvRow(2, "Panadol", "بنادول", "Paracetamol", DrugForm.Tablet, "500 mg", "GSK, UK"), rows.Single());
    }

    [Fact]
    public async Task Reads_the_columns_of_the_online_list()
    {
        var rows = await Read("id,name,arabic,active,company,price\n1,concor 10mg 30 f.c. tablets,كونكور,bisoprolol,amoun,99\n");
        Assert.Equal(new DrugCsvRow(2, "Concor 10mg 30 f.c. tablets", "كونكور", "bisoprolol", DrugForm.Tablet, null, "amoun"), rows.Single());
    }

    [Fact]
    public async Task Reads_the_semicolons_that_Excel_writes()
    {
        var rows = await Read("trade_name_en;form\nPanadol;syrup\n");
        Assert.Equal(("Panadol", DrugForm.Syrup), (rows[0].NameEn, rows[0].Form));
    }

    [Fact]
    public async Task Refuses_a_file_without_names()
    {
        var error = await Assert.ThrowsAsync<BusinessValidationException>(() => Read("<html>not found</html>"));
        Assert.Equal("DRUG.FILE_NO_NAMES", error.MessageKey);
    }

    [Fact]
    public async Task Refuses_an_encoding_that_loses_the_Arabic()
    {
        var file = new MemoryStream([.. "trade_name_ar\n"u8, 0xC8, 0xE4, 0xC7]);
        var error = await Assert.ThrowsAsync<BusinessValidationException>(() => DrugCsv.ReadAsync(file));
        Assert.Equal("DRUG.FILE_NOT_UTF8", error.MessageKey);
    }
}
