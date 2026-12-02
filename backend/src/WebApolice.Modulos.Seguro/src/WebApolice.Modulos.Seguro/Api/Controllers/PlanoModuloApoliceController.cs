using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebApolice.Modulos.Seguranca.Application.Authorization;
using WebApolice.Modulos.Seguranca.Contracts.Authorization;
using WebApolice.Modulos.Seguro.Application.Ports;
using WebApolice.Modulos.Seguro.Application.UseCases.Apolices.PlanoModulo;
using WebApolice.Modulos.Seguro.Infrastructure.Planilhas;

namespace WebApolice.Modulos.Seguro.Api.Controllers;

[ApiController, Authorize, Route("api/apolices/{apolicePublicId:guid}/modulos/{apoliceModuloPublicId:guid}/plano")]
public sealed class PlanoModuloApoliceController(PlanoModuloApoliceHandler handler) : ControllerBase
{
    [HttpGet("calculo"), AuthorizePermissao(PermissoesSeguranca.Apolices.Visualizar)]
    public async Task<IActionResult> ObterCalculo(Guid apolicePublicId, Guid apoliceModuloPublicId, CancellationToken ct) =>
        Ok(await handler.ObterCalculoAsync(apolicePublicId, apoliceModuloPublicId, ct));

    [HttpPut("calculo"), AuthorizePermissao(PermissoesSeguranca.ApolicesModulos.Alterar)]
    public async Task<IActionResult> SalvarCalculo(Guid apolicePublicId, Guid apoliceModuloPublicId, [FromBody] CalculoModuloDados dados, CancellationToken ct) =>
        Ok(await handler.SalvarCalculoAsync(apolicePublicId, apoliceModuloPublicId, dados, ct));

    [HttpGet("calculo/modelo-faixas"), AuthorizePermissao(PermissoesSeguranca.ApolicesModulos.Alterar)]
    public async Task<IActionResult> ModeloFaixas(Guid apolicePublicId, Guid apoliceModuloPublicId, CancellationToken ct)
    {
        await handler.ObterCalculoAsync(apolicePublicId, apoliceModuloPublicId, ct);
        return Ok(new { ArquivoBase64 = FaixasEtariasXlsx.ModeloBase64() });
    }

    [HttpPost("calculo/importar-faixas"), AuthorizePermissao(PermissoesSeguranca.ApolicesModulos.Alterar), RequestSizeLimit(3000000)]
    public async Task<IActionResult> ImportarFaixas(Guid apolicePublicId, Guid apoliceModuloPublicId, [FromBody] ImportarFaixasRequest dados, CancellationToken ct)
    {
        await handler.ObterCalculoAsync(apolicePublicId, apoliceModuloPublicId, ct);
        return Ok(FaixasEtariasXlsx.Importar(dados.ArquivoBase64));
    }
    [HttpGet, AuthorizePermissao(PermissoesSeguranca.Apolices.Visualizar)]
    public async Task<IActionResult> Obter(Guid apolicePublicId, Guid apoliceModuloPublicId, CancellationToken ct) =>
        Ok(await handler.ObterAsync(apolicePublicId, apoliceModuloPublicId, ct));

    [HttpPut, AuthorizePermissao(PermissoesSeguranca.ApolicesModulos.Alterar)]
    public async Task<IActionResult> SalvarPlano(Guid apolicePublicId, Guid apoliceModuloPublicId, [FromBody] PlanoModuloDados dados, CancellationToken ct) =>
        Ok(await handler.SalvarPlanoAsync(apolicePublicId, apoliceModuloPublicId, dados, ct));

    [HttpGet("coberturas/opcoes"), AuthorizePermissao(PermissoesSeguranca.Apolices.Visualizar)]
    public async Task<IActionResult> OpcoesCoberturas(Guid apolicePublicId, Guid apoliceModuloPublicId, CancellationToken ct,
        [FromQuery] int pagina = 1, [FromQuery] int tamanho = 100) =>
        Ok(await handler.OpcoesCoberturasAsync(apolicePublicId, apoliceModuloPublicId, pagina, tamanho, ct));

    [HttpPost("coberturas"), AuthorizePermissao(PermissoesSeguranca.ApolicesModulos.Alterar)]
    public async Task<IActionResult> VincularCobertura(Guid apolicePublicId, Guid apoliceModuloPublicId, [FromBody] CoberturaModuloDados dados, CancellationToken ct) =>
        StatusCode(201, await handler.SalvarCoberturaAsync(apolicePublicId, apoliceModuloPublicId, null, dados, ct));

    [HttpPut("coberturas/{vinculoPublicId:guid}"), AuthorizePermissao(PermissoesSeguranca.ApolicesModulos.Alterar)]
    public async Task<IActionResult> AlterarCobertura(Guid apolicePublicId, Guid apoliceModuloPublicId, Guid vinculoPublicId,
        [FromBody] CoberturaModuloDados dados, CancellationToken ct) =>
        Ok(await handler.SalvarCoberturaAsync(apolicePublicId, apoliceModuloPublicId, vinculoPublicId, dados, ct));
}

public sealed record ImportarFaixasRequest(string ArquivoBase64);
