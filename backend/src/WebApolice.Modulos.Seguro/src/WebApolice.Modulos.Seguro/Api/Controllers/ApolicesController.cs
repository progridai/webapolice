using WebApolice.Modulos.Seguranca.Contracts.Authorization;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebApolice.Modulos.Seguranca.Application.Authorization;
using WebApolice.Modulos.Seguro.Api.Controllers.Requests;
using WebApolice.Modulos.Seguro.Application.UseCases.Apolices.CriarApolice;
using WebApolice.Modulos.Seguro.Application.UseCases.Apolices.ListarApolices;

namespace WebApolice.Modulos.Seguro.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ApolicesController : ControllerBase
{
    public ApolicesController()
    {
    }

    [HttpGet]
    [AuthorizePermissao(PermissoesSeguranca.Apolices.Visualizar)]
    public async Task<IActionResult> Get(
        [FromQuery] int pagina,
        [FromQuery] int tamanhoPagina,
        [FromQuery] string? busca,
        [FromQuery] string? status,
        [FromQuery] bool? ativo,
        [FromQuery] Guid? estipulanteId,
        [FromQuery] Guid? seguradoraId,
        [FromQuery] string? tipoRamo,
        [FromQuery] DateTime? vigenciaDataReferencia,
        [FromServices] ListarApolicesHandler handler,
        CancellationToken cancellationToken)
    {
        var query = new ListarApolicesQuery(
            pagina,
            tamanhoPagina,
            busca,
            status,
            ativo,
            estipulanteId,
            seguradoraId,
            tipoRamo,
            vigenciaDataReferencia);

        var result = await handler.Handle(query, cancellationToken);
        return Ok(result);
    }

    [HttpPost]
    [AuthorizePermissao(PermissoesSeguranca.Apolices.Inserir)]
    public async Task<IActionResult> Post(
        [FromBody] CriarApoliceRequest request,
        [FromServices] CriarApoliceHandler handler,
        CancellationToken cancellationToken)
    {
        var command = new CriarApoliceCommand(
            request.EstipulanteId,
            request.SeguradoraId,
            request.CorretoraId,
            request.Nome,
            request.DataInicioVigencia,
            request.DataFimVigencia,
            request.DataAniversario,
            request.Observacao
        );

        var result = await handler.Handle(command, cancellationToken);

        return CreatedAtAction("GetById", new { publicId = result.PublicId }, result);
    }

    [HttpPut("{publicId:guid}")]
    [AuthorizePermissao(PermissoesSeguranca.Apolices.Alterar)]
    public async Task<IActionResult> Put(
        Guid publicId,
        [FromBody] AlterarApoliceRequest request,
        [FromServices] WebApolice.Modulos.Seguro.Application.UseCases.Apolices.AlterarApolice.AlterarApoliceHandler handler,
        CancellationToken cancellationToken)
    {
        var command = new WebApolice.Modulos.Seguro.Application.UseCases.Apolices.AlterarApolice.AlterarApoliceCommand(
            publicId,
            request.EstipulanteId,
            request.SeguradoraId,
            request.CorretoraId,
            request.Nome,
            request.DataInicioVigencia,
            request.DataFimVigencia,
            request.DataAniversario,
            request.Observacao
        );

        await handler.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpGet("{publicId}")]
    [AuthorizePermissao(PermissoesSeguranca.Apolices.Visualizar)]
    public async Task<IActionResult> GetById(
        Guid publicId,
        [FromServices] WebApolice.Modulos.Seguro.Application.UseCases.Apolices.ObterApolice.ObterApoliceHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new WebApolice.Modulos.Seguro.Application.UseCases.Apolices.ObterApolice.ObterApolicePorPublicIdQuery(publicId), cancellationToken);
        if (result == null) return NotFound();
        return Ok(result);
    }


    [HttpGet("{publicId}/subestipulantes")]
    [AuthorizePermissao(PermissoesSeguranca.Apolices.Visualizar)]
    public async Task<IActionResult> GetSubestipulantes(
        Guid publicId,
        [FromServices] WebApolice.Modulos.Seguro.Application.UseCases.Apolices.ListarSubestipulantes.ListarApoliceSubestipulantesHandler handler,
        CancellationToken cancellationToken)
    {
        var query = new WebApolice.Modulos.Seguro.Application.UseCases.Apolices.ListarSubestipulantes.ListarApoliceSubestipulantesQuery(publicId);
        var result = await handler.Handle(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{publicId}/universo-permitido")]
    [AuthorizePermissao(PermissoesSeguranca.Apolices.Visualizar)]
    public async Task<IActionResult> GetUniversoPermitido(
        Guid publicId,
        [FromServices] WebApolice.Modulos.Seguro.Application.UseCases.Apolices.ObterUniversoPermitido.ObterApoliceUniversoPermitidoHandler handler,
        CancellationToken cancellationToken)
    {
        var query = new WebApolice.Modulos.Seguro.Application.UseCases.Apolices.ObterUniversoPermitido.ObterApoliceUniversoPermitidoQuery(publicId);
        var result = await handler.Handle(query, cancellationToken);
        if (result == null) return NotFound();
        return Ok(result);
    }

    [HttpGet("{publicId}/historico")]
    [AuthorizePermissao(PermissoesSeguranca.Apolices.Visualizar)]
    public async Task<IActionResult> GetHistorico(
        Guid publicId,
        [FromQuery] int pagina,
        [FromQuery] int tamanhoPagina,
        [FromServices] WebApolice.Modulos.Seguro.Application.UseCases.Apolices.ListarHistorico.ListarApoliceHistoricoHandler handler,
        CancellationToken cancellationToken)
    {
        var query = new WebApolice.Modulos.Seguro.Application.UseCases.Apolices.ListarHistorico.ListarApoliceHistoricoQuery(publicId, pagina, tamanhoPagina);
        var result = await handler.Handle(query, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{publicId}/ramos")]
    [AuthorizePermissao(PermissoesSeguranca.ApolicesRamos.Inserir)]
    public async Task<IActionResult> PostRamo(
        Guid publicId,
        [FromBody] VincularRamoApoliceRequest request,
        [FromServices] WebApolice.Modulos.Seguro.src.WebApolice.Modulos.Seguro.Application.UseCases.Apolices.VincularRamo.VincularRamoApoliceHandler handler,
        [FromServices] WebApolice.Modulos.Seguranca.Application.Ports.IContextoUsuarioAutenticado userContext,
        CancellationToken cancellationToken)
    {
        var command = new WebApolice.Modulos.Seguro.src.WebApolice.Modulos.Seguro.Application.UseCases.Apolices.VincularRamo.VincularRamoApoliceCommand
        {
            ApolicePublicId = publicId,
            RamoPublicId = request.RamoPublicId,
            NumeroApolice = request.NumeroApolice,
            IofPercentual = request.IofPercentual,
            UsuarioPublicId = Guid.Parse(userContext.KeycloakSub ?? Guid.Empty.ToString())
        };
        await handler.Handle(command, cancellationToken);
        return Ok();
    }

    [HttpPut("{publicId}/ramos/{ramoPublicId}")]
    [AuthorizePermissao(PermissoesSeguranca.ApolicesRamos.Alterar)]
    public async Task<IActionResult> PutRamo(
        Guid publicId,
        Guid ramoPublicId,
        [FromBody] AtualizarRamoApoliceRequest request,
        [FromServices] WebApolice.Modulos.Seguro.src.WebApolice.Modulos.Seguro.Application.UseCases.Apolices.AtualizarRamo.AtualizarRamoApoliceHandler handler,
        [FromServices] WebApolice.Modulos.Seguranca.Application.Ports.IContextoUsuarioAutenticado userContext,
        CancellationToken cancellationToken)
    {
        var command = new WebApolice.Modulos.Seguro.src.WebApolice.Modulos.Seguro.Application.UseCases.Apolices.AtualizarRamo.AtualizarRamoApoliceCommand
        {
            ApolicePublicId = publicId,
            RamoPublicId = ramoPublicId,
            NumeroApolice = request.NumeroApolice,
            IofPercentual = request.IofPercentual,
            UsuarioPublicId = Guid.Parse(userContext.KeycloakSub ?? Guid.Empty.ToString())
        };
        await handler.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpPatch("{publicId}/ramos/{ramoPublicId}/inativar")]
    [AuthorizePermissao(PermissoesSeguranca.ApolicesRamos.Inativar)]
    public async Task<IActionResult> PatchInativarRamo(
        Guid publicId,
        Guid ramoPublicId,
        [FromServices] WebApolice.Modulos.Seguro.src.WebApolice.Modulos.Seguro.Application.UseCases.Apolices.InativarRamo.InativarRamoApoliceHandler handler,
        [FromServices] WebApolice.Modulos.Seguranca.Application.Ports.IContextoUsuarioAutenticado userContext,
        CancellationToken cancellationToken)
    {
        var command = new WebApolice.Modulos.Seguro.src.WebApolice.Modulos.Seguro.Application.UseCases.Apolices.InativarRamo.InativarRamoApoliceCommand
        {
            ApolicePublicId = publicId,
            RamoPublicId = ramoPublicId,
            UsuarioPublicId = Guid.Parse(userContext.KeycloakSub ?? Guid.Empty.ToString())
        };
        await handler.Handle(command, cancellationToken);
        return NoContent();
    }
    [HttpPost("{publicId}/subestipulantes")]
    [AuthorizePermissao(PermissoesSeguranca.ApolicesSubestipulantes.Inserir)]
    public async Task<IActionResult> PostSubestipulante(
        Guid publicId,
        [FromBody] VincularSubestipulanteApoliceRequest request,
        [FromServices] WebApolice.Modulos.Seguro.src.WebApolice.Modulos.Seguro.Application.UseCases.Apolices.VincularSubestipulante.VincularSubestipulanteApoliceHandler handler,
        [FromServices] WebApolice.Modulos.Seguranca.Application.Ports.IContextoUsuarioAutenticado userContext,
        CancellationToken cancellationToken)
    {
        var command = new WebApolice.Modulos.Seguro.src.WebApolice.Modulos.Seguro.Application.UseCases.Apolices.VincularSubestipulante.VincularSubestipulanteApoliceCommand
        {
            ApolicePublicId = publicId,
            SubestipulantePublicId = request.SubestipulantePublicId,
            DataInicio = request.DataInicio,
            DataFim = request.DataFim,
            UsuarioPublicId = Guid.Parse(userContext.KeycloakSub ?? Guid.Empty.ToString())
        };
        await handler.Handle(command, cancellationToken);
        return Ok();
    }

    [HttpPut("{publicId}/subestipulantes/{subestipulantePublicId}")]
    [AuthorizePermissao(PermissoesSeguranca.ApolicesSubestipulantes.Alterar)]
    public async Task<IActionResult> PutSubestipulante(
        Guid publicId,
        Guid subestipulantePublicId,
        [FromBody] AtualizarSubestipulanteApoliceRequest request,
        [FromServices] WebApolice.Modulos.Seguro.src.WebApolice.Modulos.Seguro.Application.UseCases.Apolices.AtualizarSubestipulante.AtualizarSubestipulanteApoliceHandler handler,
        [FromServices] WebApolice.Modulos.Seguranca.Application.Ports.IContextoUsuarioAutenticado userContext,
        CancellationToken cancellationToken)
    {
        var command = new WebApolice.Modulos.Seguro.src.WebApolice.Modulos.Seguro.Application.UseCases.Apolices.AtualizarSubestipulante.AtualizarSubestipulanteApoliceCommand
        {
            ApolicePublicId = publicId,
            SubestipulantePublicId = subestipulantePublicId,
            DataInicio = request.DataInicio,
            DataFim = request.DataFim,
            UsuarioPublicId = Guid.Parse(userContext.KeycloakSub ?? Guid.Empty.ToString())
        };
        await handler.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpPatch("{publicId}/subestipulantes/{subestipulantePublicId}/inativar")]
    [AuthorizePermissao(PermissoesSeguranca.ApolicesSubestipulantes.Inativar)]
    public async Task<IActionResult> PatchInativarSubestipulante(
        Guid publicId,
        Guid subestipulantePublicId,
        [FromServices] WebApolice.Modulos.Seguro.src.WebApolice.Modulos.Seguro.Application.UseCases.Apolices.InativarSubestipulante.InativarSubestipulanteApoliceHandler handler,
        [FromServices] WebApolice.Modulos.Seguranca.Application.Ports.IContextoUsuarioAutenticado userContext,
        CancellationToken cancellationToken)
    {
        var command = new WebApolice.Modulos.Seguro.src.WebApolice.Modulos.Seguro.Application.UseCases.Apolices.InativarSubestipulante.InativarSubestipulanteApoliceCommand
        {
            ApolicePublicId = publicId,
            SubestipulantePublicId = subestipulantePublicId,
            UsuarioPublicId = Guid.Parse(userContext.KeycloakSub ?? Guid.Empty.ToString())
        };
        await handler.Handle(command, cancellationToken);
        return NoContent();
    }


    [HttpGet("{publicId}/vidas")]
    [AuthorizePermissao(PermissoesSeguranca.Apolices.Visualizar)]
    public async Task<IActionResult> GetVidas(
        Guid publicId,
        [FromQuery] int pagina,
        [FromQuery] int tamanhoPagina,
        [FromQuery] string? busca,
        [FromQuery] string? status,
        [FromQuery] Guid? apoliceSubgrupoPublicId,
        [FromQuery] Guid? apoliceModuloPublicId,
        [FromQuery] DateOnly? vigenciaDataReferencia,
        [FromServices] WebApolice.Modulos.Seguro.Application.UseCases.Apolices.ListarVidas.ListarApoliceVidasHandler handler,
        CancellationToken cancellationToken)
    {
        var query = new WebApolice.Modulos.Seguro.Application.UseCases.Apolices.ListarVidas.ListarApoliceVidasQuery(
            publicId,
            pagina,
            tamanhoPagina,
            busca,
            status,
            apoliceSubgrupoPublicId,
            apoliceModuloPublicId,
            vigenciaDataReferencia);
        var result = await handler.Handle(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{publicId}/vidas/{vidaPublicId:guid}")]
    [AuthorizePermissao(PermissoesSeguranca.Apolices.Visualizar)]
    public async Task<IActionResult> GetVidaById(
        Guid publicId,
        Guid vidaPublicId,
        [FromServices] WebApolice.Modulos.Seguro.Application.UseCases.Apolices.ObterApoliceVida.ObterApoliceVidaHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(
            new WebApolice.Modulos.Seguro.Application.UseCases.Apolices.ObterApoliceVida.ObterApoliceVidaQuery(publicId, vidaPublicId),
            cancellationToken);
        if (result == null) return NotFound();
        return Ok(result);
    }

    [HttpPost("{publicId}/vidas")]
    [AuthorizePermissao(PermissoesSeguranca.ApolicesVidas.Inserir)]
    public async Task<IActionResult> PostVida(
        Guid publicId,
        [FromBody] CriarApoliceVidaRequest request,
        [FromServices] WebApolice.Modulos.Seguro.src.WebApolice.Modulos.Seguro.Application.UseCases.Apolices.CriarApoliceVida.CriarApoliceVidaHandler handler,
        [FromServices] WebApolice.Modulos.Seguranca.Application.Ports.IContextoUsuarioAutenticado userContext,
        [FromServices] IAuthorizationService authorization,
        CancellationToken cancellationToken)
    {
        if ((request.NovaMatricula is not null || request.CompletarVinculoSemEstipulante) && !(await authorization.AuthorizeAsync(User, null,
            PermissoesSeguranca.PrefixoPolicy + PermissoesSeguranca.Clientes.Alterar)).Succeeded)
            return Forbid();

        var command = new WebApolice.Modulos.Seguro.src.WebApolice.Modulos.Seguro.Application.UseCases.Apolices.CriarApoliceVida.CriarApoliceVidaCommand
        {
            ApolicePublicId = publicId,
            ClientePublicId = request.ClientePublicId,
            ApoliceSubgrupoPublicId = request.ApoliceSubgrupoPublicId,
            ApoliceModuloPublicId = request.ApoliceModuloPublicId,
            ClienteVinculoPublicId = request.ClienteVinculoPublicId,
            NovaMatricula = request.NovaMatricula,
            CompletarVinculoSemEstipulante = request.CompletarVinculoSemEstipulante,
            DataInicioVigencia = request.DataInicioVigencia,
            DataFimVigencia = request.DataFimVigencia,
            Observacao = request.Observacao,
            UsuarioPublicId = Guid.Parse(userContext.KeycloakSub ?? Guid.Empty.ToString())
        };
        var vidaPublicId = await handler.Handle(command, cancellationToken);
        return CreatedAtAction("GetVidaById", new { publicId, vidaPublicId }, new { publicId = vidaPublicId });
    }

    [HttpPut("{publicId}/vidas/{vidaPublicId:guid}")]
    [AuthorizePermissao(PermissoesSeguranca.ApolicesVidas.Alterar)]
    public async Task<IActionResult> PutVida(
        Guid publicId,
        Guid vidaPublicId,
        [FromBody] AlterarApoliceVidaRequest request,
        [FromServices] WebApolice.Modulos.Seguro.src.WebApolice.Modulos.Seguro.Application.UseCases.Apolices.AlterarApoliceVida.AlterarApoliceVidaHandler handler,
        [FromServices] WebApolice.Modulos.Seguranca.Application.Ports.IContextoUsuarioAutenticado userContext,
        [FromServices] IAuthorizationService authorization,
        CancellationToken cancellationToken)
    {
        if ((request.NovaMatricula is not null || request.CompletarVinculoSemEstipulante) && !(await authorization.AuthorizeAsync(User, null,
            PermissoesSeguranca.PrefixoPolicy + PermissoesSeguranca.Clientes.Alterar)).Succeeded)
            return Forbid();

        var command = new WebApolice.Modulos.Seguro.src.WebApolice.Modulos.Seguro.Application.UseCases.Apolices.AlterarApoliceVida.AlterarApoliceVidaCommand
        {
            ApolicePublicId = publicId,
            ApoliceVidaPublicId = vidaPublicId,
            DataInicioVigencia = request.DataInicioVigencia,
            DataFimVigencia = request.DataFimVigencia,
            Observacao = request.Observacao,
            ApoliceSubgrupoPublicId = request.ApoliceSubgrupoPublicId,
            ApoliceModuloPublicId = request.ApoliceModuloPublicId,
            ClienteVinculoPublicId = request.ClienteVinculoPublicId,
            NovaMatricula = request.NovaMatricula,
            CompletarVinculoSemEstipulante = request.CompletarVinculoSemEstipulante,
            UsuarioPublicId = Guid.Parse(userContext.KeycloakSub ?? Guid.Empty.ToString())
        };
        await handler.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpGet("{publicId:guid}/vidas/vinculos-disponiveis")]
    [AuthorizePermissao(PermissoesSeguranca.Apolices.Visualizar)]
    public async Task<IActionResult> VinculosDisponiveis(Guid publicId, [FromQuery] Guid clientePublicId,
        [FromServices] WebApolice.Modulos.Seguro.Application.UseCases.Apolices.Vinculos.ListarVinculosVidaHandler handler,
        CancellationToken ct, [FromQuery] int pagina = 1, [FromQuery] int tamanhoPagina = 20) =>
        Ok(await handler.Handle(publicId, clientePublicId, pagina, tamanhoPagina, ct));

    [HttpPatch("{publicId}/vidas/{vidaPublicId:guid}/inativar")]
    [AuthorizePermissao(PermissoesSeguranca.ApolicesVidas.Inativar)]
    public async Task<IActionResult> PatchInativarVida(
        Guid publicId,
        Guid vidaPublicId,
        [FromServices] WebApolice.Modulos.Seguro.src.WebApolice.Modulos.Seguro.Application.UseCases.Apolices.InativarApoliceVida.InativarApoliceVidaHandler handler,
        [FromServices] WebApolice.Modulos.Seguranca.Application.Ports.IContextoUsuarioAutenticado userContext,
        CancellationToken cancellationToken)
    {
        var command = new WebApolice.Modulos.Seguro.src.WebApolice.Modulos.Seguro.Application.UseCases.Apolices.InativarApoliceVida.InativarApoliceVidaCommand
        {
            ApolicePublicId = publicId,
            ApoliceVidaPublicId = vidaPublicId,
            UsuarioPublicId = Guid.Parse(userContext.KeycloakSub ?? Guid.Empty.ToString())
        };
        await handler.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{publicId:guid}/vidas/{vidaPublicId:guid}")]
    [AuthorizePermissao(PermissoesSeguranca.ApolicesVidas.Excluir)]
    public async Task<IActionResult> ExcluirVida(Guid publicId, Guid vidaPublicId,
        [FromServices] WebApolice.Modulos.Seguro.Application.UseCases.Apolices.ExcluirApoliceVida.ExcluirApoliceVidaHandler handler,
        [FromServices] WebApolice.Modulos.Seguranca.Application.Ports.IContextoUsuarioAutenticado userContext,
        CancellationToken ct)
    {
        await handler.Handle(new(publicId, vidaPublicId,
            Guid.Parse(userContext.KeycloakSub ?? Guid.Empty.ToString())), ct);
        return NoContent();
    }

    // ── Subgrupos da Apólice ──────────────────────────────────────────────────
    // Subgrupo é uma divisão contextual da Apólice (não é cadastro global).
    // Leitura: apolices.visualizar | Escrita: apolices.subgrupos.*

    [HttpGet("{publicId}/subgrupos")]
    [AuthorizePermissao(PermissoesSeguranca.Apolices.Visualizar)]
    public async Task<IActionResult> GetSubgrupos(
        Guid publicId,
        [FromServices] WebApolice.Modulos.Seguro.Application.UseCases.Apolices.ListarSubgrupos.ListarApoliceSubgruposHandler handler,
        CancellationToken cancellationToken)
    {
        var query = new WebApolice.Modulos.Seguro.Application.UseCases.Apolices.ListarSubgrupos.ListarApoliceSubgruposQuery(publicId);
        var result = await handler.Handle(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{publicId}/subgrupos/{subgrupoPublicId:guid}")]
    [AuthorizePermissao(PermissoesSeguranca.Apolices.Visualizar)]
    public async Task<IActionResult> GetSubgrupo(
        Guid publicId,
        Guid subgrupoPublicId,
        [FromServices] WebApolice.Modulos.Seguro.Application.UseCases.Apolices.ObterSubgrupo.ObterApoliceSubgrupoHandler handler,
        CancellationToken cancellationToken)
    {
        var query = new WebApolice.Modulos.Seguro.Application.UseCases.Apolices.ObterSubgrupo.ObterApoliceSubgrupoPorPublicIdQuery(publicId, subgrupoPublicId);
        var result = await handler.Handle(query, cancellationToken);
        if (result == null) return NotFound();
        return Ok(result);
    }

    [HttpPost("{publicId}/subgrupos")]
    [AuthorizePermissao(PermissoesSeguranca.ApolicesSubgrupos.Inserir)]
    public async Task<IActionResult> PostSubgrupo(
        Guid publicId,
        [FromBody] CriarSubgrupoApoliceRequest request,
        [FromServices] WebApolice.Modulos.Seguro.Application.UseCases.Apolices.CriarSubgrupo.CriarSubgrupoApoliceHandler handler,
        CancellationToken cancellationToken)
    {
        var command = new WebApolice.Modulos.Seguro.Application.UseCases.Apolices.CriarSubgrupo.CriarSubgrupoApoliceCommand
        {
            ApolicePublicId = publicId,
            Nome = request.Nome,
            Codigo = request.Codigo,
            Observacao = request.Observacao,
            ConvenioCobrancaPublicId = request.ConvenioCobrancaPublicId
        };
        var subgrupoPublicId = await handler.Handle(command, cancellationToken);
        return CreatedAtAction("GetSubgrupo", new { publicId, subgrupoPublicId }, new { subgrupoPublicId });
    }

    [HttpPut("{publicId}/subgrupos/{subgrupoPublicId:guid}")]
    [AuthorizePermissao(PermissoesSeguranca.ApolicesSubgrupos.Alterar)]
    public async Task<IActionResult> PutSubgrupo(
        Guid publicId,
        Guid subgrupoPublicId,
        [FromBody] AlterarSubgrupoApoliceRequest request,
        [FromServices] WebApolice.Modulos.Seguro.Application.UseCases.Apolices.AlterarSubgrupo.AlterarSubgrupoApoliceHandler handler,
        CancellationToken cancellationToken)
    {
        var command = new WebApolice.Modulos.Seguro.Application.UseCases.Apolices.AlterarSubgrupo.AlterarSubgrupoApoliceCommand
        {
            ApolicePublicId = publicId,
            SubgrupoPublicId = subgrupoPublicId,
            Nome = request.Nome,
            Codigo = request.Codigo,
            Observacao = request.Observacao,
            ConvenioCobrancaPublicId = request.ConvenioCobrancaPublicId
        };
        await handler.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpPatch("{publicId}/subgrupos/{subgrupoPublicId:guid}/inativar")]
    [AuthorizePermissao(PermissoesSeguranca.ApolicesSubgrupos.Inativar)]
    public async Task<IActionResult> PatchInativarSubgrupo(
        Guid publicId,
        Guid subgrupoPublicId,
        [FromServices] WebApolice.Modulos.Seguro.Application.UseCases.Apolices.InativarSubgrupo.InativarSubgrupoApoliceHandler handler,
        CancellationToken cancellationToken)
    {
        var command = new WebApolice.Modulos.Seguro.Application.UseCases.Apolices.InativarSubgrupo.InativarSubgrupoApoliceCommand
        {
            ApolicePublicId = publicId,
            SubgrupoPublicId = subgrupoPublicId
        };
        await handler.Handle(command, cancellationToken);
        return NoContent();
    }
}

