using System.IO.Compression;
using System.Text;
using WebApolice.Modulos.Seguro.Infrastructure.Planilhas;
using WebApolice.SharedKernel.Application.Exceptions;

namespace WebApolice.Integration.Tests.Modulos.Seguro;

public sealed class FaixasEtariasXlsxTests
{
    private static string Planilha(string linhas, bool compartilhada = false)
    {
        using var memory = new MemoryStream(Convert.FromBase64String(FaixasEtariasXlsx.ModeloBase64()));
        using var destino = new MemoryStream(); memory.CopyTo(destino);
        using (var zip = new ZipArchive(destino, ZipArchiveMode.Update, true))
        {
            var entry = zip.GetEntry("xl/worksheets/sheet1.xml")!;
            string xml;
            using (var reader = new StreamReader(entry.Open())) xml = reader.ReadToEnd();
            entry.Delete();
            using (var writer = new StreamWriter(zip.CreateEntry("xl/worksheets/sheet1.xml").Open(), new UTF8Encoding(false)))
                writer.Write(xml.Replace("</sheetData>", linhas + "</sheetData>"));
            if (compartilhada)
            {
                using var writer = new StreamWriter(zip.CreateEntry("xl/sharedStrings.xml").Open());
                writer.Write("<sst xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><si><t>0,5975</t></si></sst>");
            }
        }
        return Convert.ToBase64String(destino.ToArray());
    }

    [Fact]
    public void ModeloTemCabecalhosEImportacaoAceitaNumerosETextoComVirgula()
    {
        var arquivo = Planilha("""
            <row r="2"><c r="A2"><v>14</v></c><c r="B2"><v>35</v></c><c r="C2" t="s"><v>0</v></c></row>
            <row r="3"><c r="A3"><v>36</v></c><c r="B3"><v>36</v></c><c r="C3"><v>0.6196</v></c></row>
            """, true);
        var faixas = FaixasEtariasXlsx.Importar(arquivo);
        Assert.Equal(2, faixas.Count); Assert.Equal(0.5975m, faixas[0].TaxaPorMil);
        Assert.Equal(36, faixas[1].IdadeAte);
    }

    [Theory]
    [InlineData("<row r=\"2\"><c r=\"A2\"><f>1+1</f><v>2</v></c></row>")]
    [InlineData("<row r=\"2\"><c r=\"A2\"><v>40</v></c><c r=\"B2\"><v>30</v></c><c r=\"C2\"><v>1</v></c></row>")]
    [InlineData("<row r=\"2\"><c r=\"A2\"><v>14</v></c><c r=\"B2\"><v>35</v></c></row>")]
    [InlineData("<row r=\"2\"><c r=\"D2\" t=\"inlineStr\"><is><t>Extra</t></is></c></row>")]
    public void RecusaFormulaFaixaInvalidaECampoAusente(string linhas) =>
        Assert.Throws<ValidacaoException>(() => FaixasEtariasXlsx.Importar(Planilha(linhas)));

    [Fact]
    public void RecusaVazioConteudoInvalidoETamanhoExcessivo()
    {
        Assert.Throws<ValidacaoException>(() => FaixasEtariasXlsx.Importar(FaixasEtariasXlsx.ModeloBase64()));
        Assert.Throws<ValidacaoException>(() => FaixasEtariasXlsx.Importar("arquivo inválido"));
        Assert.Throws<ValidacaoException>(() => FaixasEtariasXlsx.Importar(new string('A', 3000000)));
    }
}
