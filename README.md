# Pegasus Cursor

<p align="center">
  <img src="assets/icon.png" width="96" alt="Icone do Pegasus Cursor">
</p>

<p align="center">
  O cursor do Pegasus, agora no Windows e no Linux.
</p>

<p align="center">
  <img src="assets/screenshot.png" width="380" alt="Janela de configuracao no Windows">
</p>

<p align="center"><sub>Screenshot da v1.0.1. A v1.1.0 adiciona o cursor de link
e o Rainbow animado no Linux.</sub></p>

## O que e

Deixa a seta do sistema com a asa do Pegasus em qualquer programa. Tem uma
janela de configuracao para escolher a cor, ligar o **Rainbow Mode** e manter o
cursor ativo entre sessoes. A seta e o cursor de link (a mao) podem ser
personalizados.

Nao e um mouse virtual nem um overlay por cima da tela: o programa troca o
cursor de seta do sistema, do jeito que os apps de cursor personalizado fazem.

- **Windows**: app de bandeja que aplica o cursor o tempo todo e anima o
  Rainbow em tempo real.
- **Linux**: instala um tema Xcursor colorido, aplica no desktop e deixa o tema
  valendo mesmo depois de fechar a janela. O Rainbow e gravado como frames
  animados no proprio tema Xcursor, entao continua girando sem o app aberto.

## Recursos

| Recurso | Windows | Linux |
| --- | --- | --- |
| Cursor do Pegasus na seta do sistema | Sim | Sim |
| Cursor de link (mao alada) | Sim | Sim |
| Cor solida escolhida no app | Sim | Sim |
| Rainbow Mode ao vivo | Sim | Sim (animado no tema Xcursor) |
| Preview na janela | Sim | Sim (com Rainbow) |
| Iniciar com o sistema | Sim (registro do Windows) | Sim (autostart `.desktop`) |
| Restaurar o cursor anterior ao sair | Sim | Sim |
| Bandeja do sistema | Sim | Nao precisa |
| Sem instalador e sem admin | Sim | Sim |

## Baixar

Na pagina de [releases](../../releases):

- `PegasusCursor-win-x64.zip`: extraia e rode `PegasusCursor.exe`.
- `PegasusCursor-linux-x64.tar.gz`: extraia, rode `chmod +x PegasusCursor` e
  execute `./PegasusCursor`.

O Windows pode mostrar o aviso do SmartScreen por ser um app sem assinatura:
use _Mais informacoes_ e _Executar assim mesmo_.

## Usar no Windows

1. Abra o `PegasusCursor.exe`. Ele vai direto para a bandeja, perto do relogio.
2. De dois cliques no icone (ou use o menu com o botao direito) para abrir as
   configuracoes.
3. Escolha a cor, o Rainbow Mode, a velocidade e se o cursor de link usa a mao
   alada. Tudo aplica na hora.

| Acao | Resultado |
| --- | --- |
| Fechar a janela (X) | Continua rodando na bandeja |
| Duplo clique no icone | Abre as configuracoes |
| Menu da bandeja | Ativar, Rainbow Mode, cursor de link, configuracoes, restaurar, sair |
| `Sair` | Encerra e restaura o cursor (se a opcao estiver ligada) |

Abrir o `.exe` de novo nao cria uma segunda copia: so traz a janela da
instancia que ja esta rodando. Para encerrar pela linha de comando, use
`PegasusCursor.exe --quit`.

## Usar no Linux

1. Extraia o binario e execute `./PegasusCursor`.
2. Escolha a cor e deixe "Aplicar o cursor do Pegasus" ligado.
3. O Rainbow Mode ja vem ligado; ajuste a velocidade ou desligue se quiser, e
   escolha se o cursor de link usa a mao alada.
4. Ligue "Iniciar com o sistema" para reaplicar o tema a cada login.

Nao precisa deixar o app aberto: o tema fica instalado no desktop. Fechar a
janela nao desliga o cursor (a menos que "Restaurar ao sair" esteja ligado).

O Rainbow no Linux e gerado como um ciclo de frames dentro do tema Xcursor
(60 frames por tamanho, com delay calculado pela velocidade em graus/s). Ele
continua girando depois de fechar o app. O GNOME (Mutter) e o KDE Plasma
respeitam a animacao; ambientes que carregam apenas o primeiro frame mostram a
primeira cor do ciclo.

O app instala o tema em `~/.local/share/icons/PegasusCursor-1` e
`PegasusCursor-2` (dois nomes alternados para forcar o desktop a recarregar
quando a cor muda) e troca o tema ativo por um destes caminhos:

| Desktop | Como aplica |
| --- | --- |
| GNOME, Unity, Budgie, Pantheon | `gsettings org.gnome.desktop.interface cursor-theme` |
| Cinnamon | `gsettings org.cinnamon.desktop.interface cursor-theme` |
| MATE | `gsettings org.mate.peripherals-mouse cursor-theme` |
| KDE Plasma | `plasma-apply-cursortheme` (ou `kwriteconfig`) |
| XFCE | `xfconf-query` em `/Gtk/CursorThemeName` |

Se o seu desktop nao aplicar automaticamente, abra as configuracoes de cursor
do sistema e escolha `PegasusCursor-1` ou `PegasusCursor-2` (o mais recente).
O tema ja esta instalado.

Funciona em X11 e em Wayland (pelo XWayland, no caso do app). Os cursores
herdam o tema anterior, entao texto e redimensionamento continuam nativos. O
cursor de link usa `pointer` e os aliases `hand`, `hand2` e `pointing_hand`,
que os toolkits procuram. O `hand1` fica intocado para nao trocar o cursor de
agarrar. Em Flatpak/Snap, o tema do sistema pode nao ser lido dependendo do
sandbox.

### Linha de comando (Linux)

```bash
# aplica a cor salva (usado pelo autostart)
./PegasusCursor --apply

# volta ao tema anterior
./PegasusCursor --restore

# gera um tema Xcursor avulso, sem aplicar
./PegasusCursor --generate-theme /tmp/pegasus --color "#58a6ff"

# gera um tema com Rainbow animado e sem o cursor de link
./PegasusCursor --generate-theme /tmp/pegasus --rainbow --speed 30 --no-hand

# valida os temas estatico e animado gerados
./PegasusCursor --self-test
```

## Configuracao

Windows: `%APPDATA%\PegasusCursor\config.json`  
Linux: `~/.config/PegasusCursor/config.json`

```json
{
  "enabled": true,
  "color": "#e6edf3",
  "rainbow": true,
  "rainbowSpeed": 30,
  "pointerEnabled": true,
  "startWithSystem": false,
  "restoreOnExit": true
}
```

O `enabled`, a cor, o `rainbow`, a velocidade e o `pointerEnabled` sao
compartilhados pelo app de cada plataforma. No Linux, `restoreOnExit` comeca
desligado para o tema continuar valendo depois de fechar. `pointerEnabled`
liga ou desliga a mao alada no hover de links.

## Como funciona

**Windows**

- As artes sao PNGs 64x64 com a asa e com a mao do Pegasus.
- O app desenha a arte no tamanho do cursor do sistema e pinta somente os
  pixels opacos com a cor escolhida (o mesmo efeito do `source-in` do canvas).
- O hot spot da asa fica em `(3, 3)`, proporcional ao original de 32 px; o da
  mao fica na ponta do dedo indicador.
- A seta e o cursor de link sao trocados com `SetSystemCursor(OCR_NORMAL)` e
  `SetSystemCursor(OCR_HAND)`.
- O Rainbow usa passo de 150 ms e velocidade configuravel (padrao 30 graus/s),
  HSL com saturação 90% e luminosidade 62%.
- Ao sair, `SystemParametersInfo(SPI_SETCURSORS)` recarrega o esquema de
  cursores do Windows.

**Linux**

- Gera um tema Xcursor com imagens de 24, 32, 48 e 64 px, ARGB
  premultiplicado e hot spot proporcional.
- No Rainbow, grava 60 frames por tamanho com hue distribuido em 360 graus e
  delay derivado da velocidade (`360000 / (velocidade * 60)` ms, limitado a
  25..1200 ms para cobrir 5..240 graus/s).
- Instala `cursors/left_ptr` (e os aliases `default`, `arrow`,
  `top_left_arrow`) e, com o cursor de link ligado, `cursors/pointer` (e os
  aliases `hand`, `hand2`, `pointing_hand`), com
  `Inherits=<tema anterior>`.
- Troca o tema pelo comando do desktop. O tema anterior fica salvo em
  `~/.config/PegasusCursor/linux-state.json` para o botao "Restaurar".
- Alterna entre `PegasusCursor-1` e `PegasusCursor-2` para forcar o recarregamento
  do cursor quando a cor muda.

## Limitacoes

- Windows 10/11 e Linux (X11 ou Wayland). macOS nao e suportado.
- No Linux o Rainbow depende do ambiente carregar os frames animados do
  Xcursor. GNOME e KDE Plasma fazem isso; ambientes que usam apenas o primeiro
  frame mostram a primeira cor do ciclo.
- A tela de login, o UAC e jogos em fullscreen exclusivo usam o cursor padrao.
- Alguns desktops so recarregam o tema depois de sair e entrar de novo; nesse
  caso o app avisa e o tema pode ser selecionado manualmente.

## Desenvolver

Precisa do [.NET SDK 10](https://dotnet.microsoft.com/download).

```bash
# Windows (WinForms)
dotnet run --project src/PegasusCursor

# Linux (Avalonia)
dotnet run --project src/PegasusCursor.Linux
```

Gerar os binarios:

```powershell
# Windows: artifacts/PegasusCursor.exe
powershell -ExecutionPolicy Bypass -File build.ps1
```

```bash
# Linux: artifacts/linux-x64/PegasusCursor
./build.sh
```

### Diagnostico

```powershell
# Windows: aplica uma cor, confere HICON/SetSystemCursor e restaura
PegasusCursor.exe --self-test

# Windows: gera um PNG da arte colorida
PegasusCursor.exe --render preview.png --color "#58a6ff" --size 256
```

```bash
# Linux: valida o arquivo Xcursor gerado
./PegasusCursor --self-test
```

### Estrutura

```
src/
  PegasusCursor.Core/      configuracao, cores e HSL compartilhados
  PegasusCursor/           app do Windows (WinForms + bandeja)
  PegasusCursor.Linux/     app do Linux (Avalonia + Xcursor)
assets/                    arte (asa e mao), icones e screenshots
tools/make_icon.py         gera o .ico a partir da arte (requer Pillow)
tools/make_hand.py         gera a arte da mão a partir da fonte (requer Pillow)
.github/workflows/         build e releases automaticas
```

Releases: todo push na `main` atualiza a release `latest` (pre-release), e tags
`v*` criam releases versionadas, ambas com os binarios de Windows e Linux.

## Licença

Código e arte deste repositório: MIT, veja [LICENSE](LICENSE).
