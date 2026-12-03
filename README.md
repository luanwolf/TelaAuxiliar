<div align="center">
  <img src="assets/banner.png" alt="Tela Auxiliar" width="520" />

  <p>
    <a href="https://github.com/luanwolf/TelaAuxiliar/releases/latest"><img alt="Versão" src="https://img.shields.io/badge/versão-1.0.0-4CC2FF?style=flat-square" /></a>
    <img alt="Plataforma" src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?style=flat-square&logo=windows&logoColor=white" />
    <img alt="C#" src="https://img.shields.io/badge/C%23-WinForms-512BD4?style=flat-square&logo=dotnet&logoColor=white" />
    <img alt="Tamanho" src="https://img.shields.io/badge/tamanho-~60%20KB-2b3140?style=flat-square" />
    <a href="LICENSE"><img alt="Licença" src="https://img.shields.io/badge/licença-MIT-2b3140?style=flat-square" /></a>
  </p>
</div>

Veja e controle o segundo monitor sem olhar para ele. Feito para o mestre de RPG que deixa um monitor portátil
**virado para os jogadores**: o Tela Auxiliar mostra esse monitor ao vivo numa janela da sua tela principal, e
tudo o que você clica, arrasta e rola nela acontece lá. Dá pra trocar o mapa, mover a janela de iniciativa ou
pausar a música sem levantar da cadeira nem girar o monitor.

Feito por **Heyash**.

![Prévia do Tela Auxiliar (cena simulada)](assets/preview.png)

## Começando

1. Baixe o `TelaAuxiliar.exe` na [página de releases](https://github.com/luanwolf/TelaAuxiliar/releases/latest).
2. Conecte o segundo monitor e abra o `.exe`. Não tem instalação: é um único arquivo de uns 60 KB.
3. A janela já abre mostrando o monitor secundário. Deixe ela num canto da tela principal e pronto.

> [!TIP]
> Ligue **Fixar no topo** na barra do app para a prévia ficar sempre por cima do VTT, das fichas e do Discord.

## O que dá pra fazer

### Na prévia

| Ação | O que acontece no outro monitor |
| --- | --- |
| Clique | Clica naquele ponto. O mouse volta sozinho para onde estava |
| Duplo clique | Duplo clique normal (abrir arquivo, entrar em tela cheia no player etc.) |
| Arrastar | Move a janela que está embaixo do ponteiro. Janela maximizada é restaurada antes |
| **Ctrl** + arrastar | Arrasta *dentro* do app: tokens no mapa, arquivos, abas |
| Rodinha | Rola o conteúdo (zoom do mapa, lista de músicas, PDF) |
| Botão direito | Menu da janela: Maximizar, Restaurar, Minimizar, Enviar ao monitor principal, Fechar |
| Teclado | Vai para a última janela clicada, então F11, Espaço e atalhos do VTT funcionam |

Ao passar o mouse, a janela que vai receber o clique ganha um **contorno na cor de destaque** do Windows e uma
etiqueta com o nome dela. Assim você sabe onde vai clicar antes de clicar.

### Na barra do app

| Controle | Detalhe |
| --- | --- |
| Seletor de monitor | Mostra o monitor e a resolução. Clique para trocar de monitor quando tiver mais de dois |
| Trazer janela | Lista as janelas abertas nos outros monitores e manda a escolhida para o monitor exibido |
| Fixar no topo | Deixa a prévia sempre por cima das outras janelas |
| `?` | Passe o mouse para ver o resumo dos atalhos |

### Visual

Tema escuro do Windows 11: barra de título escura, menus com cantos arredondados, ícones Segoe Fluent e a cor
de destaque que você escolheu nas configurações do Windows.

## Dicas do dia a dia

- **Abrir o mapa no monitor dos jogadores:** abra o VTT na tela principal, clique em _Trazer janela_ e escolha a
  janela. Depois clique com o botão direito na prévia e use _Maximizar_, ou clique na janela e aperte F11.
- **Mover token sem trocar de tela:** segure **Ctrl** e arraste na prévia. O arrasto acontece quando você solta
  o botão.
- **Escala diferente nos monitores (125%, 150%):** sem problema, o app calcula as coordenadas em pixels reais de
  cada monitor.
- **Leve de verdade:** a prévia atualiza cerca de 10 vezes por segundo e para de capturar quando a janela está
  minimizada.

> [!IMPORTANT]
> Programas abertos **como administrador** não aceitam cliques nem movimentos vindos de um app comum (é
> uma proteção do Windows). Se precisar controlar um deles, abra o Tela Auxiliar como administrador também.
>
> Achou um bug? Abra uma [issue](https://github.com/luanwolf/TelaAuxiliar/issues) com os passos, a versão do
> Windows e a escala de cada monitor.

## Desenvolvimento

<details>
<summary>Compilar o projeto</summary>

### Pré-requisitos

Nenhum. O compilador C# do .NET Framework 4 já vem no Windows 10 e 11
(`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`).

### Compilando

```powershell
.\build.cmd
```

Gera o `TelaAuxiliar.exe` na raiz com o ícone embutido. Para conferir a matemática de coordenadas:

```powershell
Start-Process .\TelaAuxiliar.exe -ArgumentList --test -Wait -PassThru | Select-Object ExitCode
```

`ExitCode` 0 significa que passou.

### Estrutura

```text
TelaAuxiliar.cs          # o app inteiro: captura, HUD, repasse de mouse e menus
build.cmd                # compila com o csc.exe do Windows
app.ico                  # ícone (16 a 256 px)
scripts/
  make_icon.ps1          # desenha o app.ico
  build-images.ps1       # gera o banner e a prévia deste README (cena simulada)
assets/
  banner.png
  preview.png
```

### Como funciona

- **Captura:** `Graphics.CopyFromScreen` do monitor escolhido, desenhado em escala na janela.
- **Repasse do mouse:** `mouse_event` com coordenadas absolutas na área de trabalho virtual, seguido de um
  movimento de volta para a posição original, tudo na mesma fila de entrada do Windows.
- **Mover janelas:** `WindowFromPoint` + `SetWindowPos`, sem mexer no cursor.
- **DPI:** o processo roda como *Per-Monitor DPI Aware v2*, então a escala de cada monitor não desalinha os cliques.

</details>

## Licença

MIT. Os detalhes estão em [LICENSE](LICENSE).
