# Vela Player

[English](../README.md) · [简体中文](README.zh.md) · [繁體中文](README.zh-Hant.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [Español](README.es.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · **Português (Brasil)** · [Русский](README.ru.md)

Um player de mídia para Windows inspirado no [IINA](https://github.com/iina/iina): a libmpv cuida da reprodução e a interface é escrita em C# / Avalonia. Nenhum código-fonte do IINA é usado.

## Instalação

Execute `VelaSetup-<versão>.exe`. Requer Windows 10 (2004) de 64 bits ou posterior. Não é preciso instalar o .NET nem ter permissão de administrador.

- Por padrão, é instalado em `%LOCALAPPDATA%\Programs\Vela`. As configurações e o histórico ficam em `%APPDATA%\Vela`; são mantidos nas atualizações e, ao desinstalar, você escolhe se quer excluí-los.
- **Player padrão**: o instalador registra todos os formatos de áudio e vídeo. Deixe “Tornar o Vela o player padrão (abre as Configurações)” marcado na última página para abrir a página Aplicativos padrão do Windows e escolha “Definir padrão” ou selecione o Vela para cada formato. O Windows não permite que um programa faça isso por você. Depois, você pode voltar a ela em Configurações → Geral → Player padrão.
- **Miniaturas de vídeo**: após a instalação, o Explorador de Arquivos mostra um quadro de cada vídeo em vez de um ícone, na exibição Ícones médios ou maior. O próprio Vela decodifica os quadros, então rmvb, flv e outros também funcionam. Se nada mudar, verifique se “Sempre mostrar ícones, nunca miniaturas” está desmarcado em Opções de Pasta → Modo de Exibição.
- **Atualizações**: o Vela consulta o GitHub uma vez por dia e você decide se quer atualizar. O instalador baixado é verificado com SHA-256 e não é executado se não coincidir. Desative em Configurações → Geral → Atualizações ou verifique manualmente com “Buscar atualizações…” no menu.
- Instalação silenciosa: `VelaSetup-<versão>.exe /S`. Desinstalação silenciosa: `Uninstall.exe /S`.
- Para reproduzir sites de vídeo, coloque o `yt-dlp.exe` do [yt-dlp](https://github.com/yt-dlp/yt-dlp) na pasta do programa ou no PATH.
- É necessário um driver de vídeo instalado: a libmpv depende do `vulkan-1.dll` dele. Se faltar, o Vela avisa ao iniciar.
- O programa não tem assinatura de código, então o SmartScreen pode exibir um aviso na primeira execução.

## Recursos

| Categoria | Detalhes |
|---|---|
| Abrir | Arquivos, pastas, URLs, arrastar e soltar, linha de comando, janela única, player padrão |
| Reprodução | Continuar de onde parou, histórico, capítulos, loop A-B, repetir arquivo/lista, aleatório, quadro a quadro, velocidade de 0,25 a 4×, ir para um tempo |
| Interface | Controles flutuantes móveis ou inferiores, ocultação automática, miniaturas na barra de progresso, picture-in-picture, modo música, sempre visível, tela cheia |
| Idiomas | 简体中文, 繁體中文, English, 日本語, 한국어, Español, Français, Deutsch, Português (Brasil), Русский; por padrão, o do sistema |
| Vídeo | Decodificação por hardware, proporção, corte, rotação, espelhamento, desentrelaçamento, brilho/contraste/saturação/gama/matiz, capturas de tela |
| Áudio | Várias faixas, faixas externas, dispositivo de saída, atraso, equalizador de 10 bandas com predefinições |
| Legendas | Embutidas/externas, duas ao mesmo tempo, atraso, posição, estilo, codificação, busca on-line (OpenSubtitles, assrt; com sua própria chave de API) |
| Avançado | Atalhos personalizados, filtros de áudio/vídeo, informações da mídia, log, mpv.conf e scripts Lua/JS, controles de mídia do sistema (SMTC) |

Não incluídos, em comparação com o IINA: o sistema de plug-ins em JavaScript, as extensões de navegador, Touch Bar / Force Touch, o corte por seleção com o mouse e a saída HDR direta.

## Atalhos comuns

`Espaço` reproduzir/pausar · `←/→` 5 segundos · `↑/↓` volume · `F`/clique duplo tela cheia · `[`/`]` velocidade · `,`/`.` quadro a quadro · `Ctrl+L` loop A-B · `Ctrl+S` captura de tela · `Ctrl+P` lista de reprodução · `Ctrl+E` configurações de vídeo · `Ctrl+Shift+P` picture-in-picture · `Ctrl+M` modo música · `Ctrl+,` configurações

Todos podem ser alterados em Configurações → Atalhos de teclado. Um comando pode ser uma ação do player que começa com `@` ou qualquer comando do mpv.

## Linha de comando

```
Vela.exe [arquivo ou URL…] [--append] [--new-window] [--cmd=comando]
```

`--cmd` é enviado para a janela já aberta, por exemplo `Vela.exe "--cmd=cycle pause"`.

## Compilação e desenvolvimento

Consulte as [instruções em inglês](../README.md#building).

## Licença

O Vela é distribuído sob a [GPL-3.0](../LICENSE). A `libmpv-2.dll` incluída vem de [shinchiro/mpv-winbuild-cmake](https://github.com/shinchiro/mpv-winbuild-cmake) e é uma compilação GPL; a redistribuição também deve seguir a GPL, incluindo o fornecimento do código-fonte. Os ícones são do Material Icons (Apache-2.0).
