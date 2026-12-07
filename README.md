<p align="center">
  <img src="docs/img/logo.png" width="96" alt="Pulso">
</p>

<h1 align="center">Pulso</h1>
<p align="center"><b>O auto clicker que entende o que você está fazendo.</b><br>
Grátis para Windows · gravador de macros · perfis por app · sem instalar</p>

<p align="center">
  <a href="https://apps.microsoft.com/detail/9NHM1L90592K?mode=direct"><img src="https://get.microsoft.com/images/pt-br%20dark.svg" width="200" alt="Baixe na Microsoft Store"></a>
</p>
<p align="center">
  <a href="https://github.com/pipocajoga7-prog/pulso/releases/latest/download/Pulso.exe">ou baixe o Pulso.exe sem instalar</a>
  &nbsp;·&nbsp;
  <a href="https://pipocajoga7-prog.github.io/pulso/">Site</a>
</p>

<p align="center"><img src="docs/img/promo-1-capa.png" alt="Pulso" width="860"></p>

## O que ele faz

| | |
|---|---|
| **App alvo** | Escolha um app e o Pulso só clica nele. Trocou de janela? Ele pausa sozinho e volta quando você voltar. |
| **Gravador de macros** | Aperte `F8`, faça o que quiser repetir, aperte `F8` de novo. Cliques, teclas, rodinha e movimentos com o tempo exato. Toca em 0,5× a 4×. |
| **Perfis inteligentes** | Salve configurações por jogo ou app. Quando você abre o app, o perfil dele liga sozinho. |
| **Sequência com marcadores** | Monte uma rota de cliques com `F7` e veja os pontos numerados por cima da tela. |
| **CPS ao vivo** | Gráfico com os cliques por segundo reais e um mini painel flutuante no topo da tela. |
| **Mouse ou teclado** | Esquerdo, direito, meio ou qualquer tecla. Simples, duplo ou mantendo pressionado. |
| **Regras e segurança** | Liga/desliga ou só enquanto segura o atalho. Para após X cliques ou X segundos, ou na hora em que você mexer o mouse. |
| **Do seu jeito** | Tema claro, escuro ou do sistema, atalhos com Ctrl/Alt/Shift, janela redimensionável, bandeja, várias telas e escalas. |

## Como usar

1. Instale pela [Microsoft Store](https://apps.microsoft.com/detail/9NHM1L90592K) (atualiza sozinho) ou baixe o [`Pulso.exe`](https://github.com/pipocajoga7-prog/pulso/releases/latest/download/Pulso.exe) e abra (não precisa instalar).
2. Ajuste a velocidade.
3. Vá para o app ou jogo e aperte **F6**. Aperte de novo para parar.

> **Baixou o .exe e apareceu "O Windows protegeu o computador"?** É o aviso padrão para programas baixados sem assinatura digital. Clique em **Mais informações → Executar assim mesmo**, ou instale pela Microsoft Store, onde ele não aparece.

## Requisitos

- Windows 10 ou 11
- .NET Framework 4.8, que já vem no Windows

## Privacidade

O Pulso não acessa a internet e não coleta nada. Configurações, perfis e macros ficam em `%APPDATA%\Pulso`. Veja a [política de privacidade](https://pipocajoga7-prog.github.io/pulso/privacidade.html).

## Use com responsabilidade

O Pulso simula o mouse e o teclado do próprio Windows. Alguns jogos e sites proíbem macros ou automação: confira as regras antes de usar.

## Compilar a partir do código

Não precisa instalar nada além do Windows:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

O executável sai em `dist\Pulso.exe`. O código fica em [`src/`](src): `Pulso.cs` (lógica), `Pulso.xaml` (interface) e `IconGen.cs` (gera o ícone).
