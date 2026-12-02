using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using WebApolice.Modulos.Seguro.Application.Ports;
using WebApolice.Modulos.Seguro.Application.UseCases.Apolices.PlanoModulo;
using WebApolice.SharedKernel.Application.Exceptions;

namespace WebApolice.Modulos.Seguro.Infrastructure.Planilhas;

/// <summary>Formato restrito das três colunas de taxas; não executa fórmulas.</summary>
public static class FaixasEtariasXlsx
{
    private static readonly XNamespace Ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    public const int LimiteBytes = 2 * 1024 * 1024;

    public static IReadOnlyList<FaixaEtariaDados> Importar(string? base64)
    {
        if (string.IsNullOrEmpty(base64) || base64.Length > (LimiteBytes + 2) / 3 * 4)
            throw new ValidacaoException("Selecione uma planilha .xlsx de até 2 MB.");
        try
        {
            var bytes = Convert.FromBase64String(base64);
            if (bytes.Length > LimiteBytes) throw new ValidacaoException("A planilha excede 2 MB.");
            using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
            if (zip.Entries.Count > 100 || zip.Entries.Sum(e => e.Length) > 8 * 1024 * 1024)
                throw new ValidacaoException("A planilha excede o limite de conteúdo descompactado.");
            XDocument Ler(string nome)
            {
                var entry = zip.GetEntry(nome) ?? throw new ValidacaoException("Use o Modelo de planilha de faixas etárias (.xlsx).");
                using var stream = entry.Open();
                using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 8 * 1024 * 1024 });
                return XDocument.Load(reader);
            }
            var compartilhadas = zip.GetEntry("xl/sharedStrings.xml") is null ? [] :
                Ler("xl/sharedStrings.xml").Descendants(Ns + "si").Select(e => string.Concat(e.Descendants(Ns + "t").Select(t => t.Value))).ToList();
            var workbook = Ler("xl/workbook.xml");
            var sheet = workbook.Descendants(Ns + "sheet").FirstOrDefault() ?? throw new ValidacaoException("A planilha não contém abas.");
            var relId = (string?)sheet.Attribute(XName.Get("id", "http://schemas.openxmlformats.org/officeDocument/2006/relationships"));
            var rel = Ler("xl/_rels/workbook.xml.rels").Descendants().FirstOrDefault(e => (string?)e.Attribute("Id") == relId);
            var destino = (string?)rel?.Attribute("Target");
            if (destino is null || (string?)rel?.Attribute("TargetMode") == "External") throw new ValidacaoException("A aba da planilha é inválida.");
            var nomeAba = destino.StartsWith("/xl/", StringComparison.Ordinal) ? destino[1..] : "xl/" + destino;
            if (!nomeAba.StartsWith("xl/worksheets/", StringComparison.Ordinal) || nomeAba.Contains("..")) throw new ValidacaoException("A aba da planilha é inválida.");
            var rows = Ler(nomeAba).Descendants(Ns + "row").ToList();
            if (rows.Count > 1000) throw new ValidacaoException("A planilha excede 1.000 linhas.");
            string[] Valores(XElement row)
            {
                var valores = new string[3];
                Array.Fill(valores, "");
                foreach (var cell in row.Elements(Ns + "c"))
                {
                    if (cell.Element(Ns + "f") is not null) throw new ValidacaoException("Não são aceitas fórmulas. Cole somente os valores das faixas.");
                    var referencia = (string?)cell.Attribute("r") ?? "";
                    var coluna = new string(referencia.TakeWhile(char.IsLetter).ToArray());
                    var valor = (string?)cell.Element(Ns + "v") ?? string.Concat(cell.Descendants(Ns + "t").Select(t => t.Value));
                    if ((string?)cell.Attribute("t") == "s")
                    {
                        if (!int.TryParse(valor, out var i) || i < 0 || i >= compartilhadas.Count) throw new ValidacaoException("Texto compartilhado inválido na planilha.");
                        valor = compartilhadas[i];
                    }
                    if (coluna is "A" or "B" or "C") valores[coluna[0] - 'A'] = valor.Trim();
                    else if (!string.IsNullOrWhiteSpace(valor)) throw new ValidacaoException("A planilha deve conter somente as três colunas do Modelo.");
                }
                return valores;
            }
            var preenchidas = rows.Select(Valores).Where(v => v.Any(s => s.Length != 0)).ToList();
            string Cabecalho(string s) => string.Concat(s.Normalize(NormalizationForm.FormD).Where(char.IsLetterOrDigit)).ToUpperInvariant();
            if (preenchidas.Count == 0 || !preenchidas[0].Select(Cabecalho).SequenceEqual(new[] { "IDADEDE", "IDADEATE", "TAXAPORMIL" }))
                throw new ValidacaoException("Use os cabeçalhos Idade De, Idade Até e Taxa Por Mil, nessa ordem.");
            var resultado = new List<FaixaEtariaDados>();
            foreach (var linha in preenchidas.Skip(1))
            {
                if (!int.TryParse(linha[0], NumberStyles.None, CultureInfo.InvariantCulture, out var de) ||
                    !int.TryParse(linha[1], NumberStyles.None, CultureInfo.InvariantCulture, out var ate) ||
                    !decimal.TryParse(linha[2].Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var taxa))
                    throw new ValidacaoException("Cada linha deve informar idade inicial, idade final e taxa por mil numéricas, sem separador de milhar.");
                resultado.Add(new(de, ate, taxa));
            }
            ValidacaoCalculoModulo.ValidarFaixas(resultado);
            return resultado.OrderBy(f => f.IdadeDe).ToList();
        }
        catch (Exception ex) when (ex is FormatException or InvalidDataException or XmlException or OverflowException)
        {
            throw new ValidacaoException("Arquivo .xlsx inválido. Utilize o Modelo de faixas etárias.");
        }
    }

    public static string ModeloBase64()
    {
        using var memory = new MemoryStream();
        using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, true))
        {
            void Gravar(string nome, string xml)
            {
                using var writer = new StreamWriter(zip.CreateEntry(nome).Open(), new UTF8Encoding(false));
                writer.Write(xml);
            }
            Gravar("[Content_Types].xml", """
                <?xml version="1.0" encoding="UTF-8"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/></Types>
                """);
            Gravar("_rels/.rels", """
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>
                """);
            Gravar("xl/workbook.xml", """
                <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Faixas" sheetId="1" r:id="rId1"/></sheets></workbook>
                """);
            Gravar("xl/_rels/workbook.xml.rels", """
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/></Relationships>
                """);
            Gravar("xl/worksheets/sheet1.xml", """
                <worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><cols><col min="1" max="3" width="22" customWidth="1"/></cols><sheetData><row r="1"><c r="A1" t="inlineStr"><is><t>Idade De</t></is></c><c r="B1" t="inlineStr"><is><t>Idade Até</t></is></c><c r="C1" t="inlineStr"><is><t>Taxa Por Mil</t></is></c></row></sheetData></worksheet>
                """);
        }
        return Convert.ToBase64String(memory.ToArray());
    }
}
