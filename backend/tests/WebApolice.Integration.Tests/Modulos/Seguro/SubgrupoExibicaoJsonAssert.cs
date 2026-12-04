using System.Text.Json;

namespace WebApolice.Integration.Tests.Modulos.Seguro;

internal static class SubgrupoExibicaoJsonAssert
{
    internal static JsonElement Serializar<T>(T resposta) =>
        JsonSerializer.SerializeToElement(resposta, new JsonSerializerOptions(JsonSerializerDefaults.Web));

    internal static void Texto(JsonElement resposta, string propriedade, string? esperado)
    {
        Assert.True(resposta.TryGetProperty(propriedade, out var valor),
            $"A resposta pública deve conter '{propriedade}'. JSON: {resposta}");
        Assert.Equal(esperado is null ? JsonValueKind.Null : JsonValueKind.String, valor.ValueKind);
        Assert.Equal(esperado, valor.GetString());
    }
}
