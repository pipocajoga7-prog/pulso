# Como publicar o Pulso

Tudo o que dá para deixar pronto já está nesta pasta. Este guia diz o que fazer, em que ordem, e o que só você pode fazer.

## O que já está pronto

| Arquivo | Para quê |
|---|---|
| `dist/Pulso.exe` | O app (versão 2.1.0) |
| `dist/Pulso-2.1.0-Windows.zip` | O app + `LEIA-ME.txt`, para download |
| `docs/` | Site completo (página inicial + privacidade) pronto para o GitHub Pages |
| `docs/img/promo-*.png` | Imagens de divulgação 1920×1080 (servem de capturas para a Store) |
| `docs/img/og-image.png` | Imagem que aparece quando alguém compartilha o link do site |
| `store/descricao-loja.md` | Todos os textos da página da Microsoft Store, prontos para colar |
| `store/AppxManifest.xml` + `store/Assets/` | Manifesto e ícones do pacote da Store |
| `build-msix.ps1` | Gera o pacote `.msix` para a Store |
| `sign.ps1` | Assina o `.exe` se um dia você comprar um certificado |
| `README.md`, `CHANGELOG.md` | Página do projeto no GitHub e histórico de versões |

## 1. Teste em outros PCs (antes de anunciar)

Peça para 2 ou 3 amigos abrirem o Pulso e conferirem esta lista. Se algo der errado, peça para eles irem em **Ajustes → Copiar diagnóstico** e te mandarem o texto.

- [ ] Abre sem erro (Windows 10 e Windows 11)
- [ ] F6 clica no lugar certo num jogo em tela cheia e num site
- [ ] Notebook com escala de tela 125% ou 150% (Configurações → Tela → Escala)
- [ ] PC com 2 monitores: ponto fixo e sequência clicam no monitor certo, marcadores aparecem no lugar
- [ ] Gravar uma macro com F8 e tocar no modo Macro
- [ ] Tema claro e escuro, minimizar para a bandeja
- [ ] Um app aberto como administrador mostra o aviso e "Reiniciar como administrador" resolve

## 2. GitHub: download grátis + site (eu posso fazer isso por você)

Com a sua autorização eu crio o repositório público `pulso` na sua conta, envio o código, publico a versão 2.1.0 com o `Pulso.exe` e o `.zip` e ligo o site. Os links do site e do README já apontam para:

- Download: `https://github.com/pipocajoga7-prog/pulso/releases/latest/download/Pulso.exe`
- Site: `https://pipocajoga7-prog.github.io/pulso/`

Antes, escolha uma licença (sugestão: **MIT**, que deixa qualquer um usar e modificar o código).

Se preferir fazer sozinho:

```powershell
cd Pulso
git init; git add .; git commit -m "Pulso 2.1.0"
gh repo create pulso --public --source . --push
gh release create v2.1.0 dist\Pulso.exe dist\Pulso-2.1.0-Windows.zip --title "Pulso 2.1.0" --notes-file CHANGELOG.md
gh api -X POST repos/pipocajoga7-prog/pulso/pages -f "source[branch]=main" -f "source[path]=/docs"
```

## 3. VirusTotal (passa confiança)

1. Entre em virustotal.com e envie o `dist/Pulso.exe`.
2. Copie o link do resultado e cole na descrição da versão no GitHub.

Auto clickers às vezes levam alerta falso de antivírus menores porque simulam mouse e teclado. Se algum acusar, use o formulário de "falso positivo" do próprio antivírus. O Windows Defender já analisou o `Pulso.exe` e não encontrou nada.

## 4. Tirar o aviso "O Windows protegeu o computador"

O aviso aparece porque o `.exe` não tem assinatura digital. Caminhos:

**A) Microsoft Store (recomendado, grátis).** Desde setembro de 2025, a conta de desenvolvedor individual é gratuita, e a Store assina o pacote por você. Quem instala pela Store não vê aviso nenhum e ainda recebe atualizações automáticas.

1. ✅ Conta de desenvolvedor criada.
2. ✅ Nome reservado: **Pulso Auto Clicker** (Store ID `9NHM1L90592K`). A reserva vale 3 meses: envie antes disso.
3. ✅ Identidade do produto já está no `build-msix.ps1` (`Noton.PulsoAutoClicker`, editor `Noton`).
4. Gere o pacote (precisa do `makeappx`: Windows SDK ou o pacote NuGet `Microsoft.Windows.SDK.BuildTools`):
   ```powershell
   powershell -ExecutionPolicy Bypass -File build-msix.ps1 -MakeAppx "C:\caminho\makeappx.exe"
   ```
5. Na submissão, envie `dist/PulsoAutoClicker-2.1.0.0.msix`, cole os textos de `store/descricao-loja.md` e use as imagens `docs/img/promo-*.png` como capturas de tela.
6. Classificação etária: responda o questionário (sem violência, sem compras, sem conteúdo de usuários) → livre.
7. ✅ Aprovado e publicado em 7/12/2026: https://apps.microsoft.com/detail/9NHM1L90592K (classificação Livre). O selo da Store já está no site e no README.

**B) Certificado de assinatura de código.** Custa caro (algumas centenas de dólares por ano). O serviço barato da Microsoft (Artifact Signing, US$ 9,99/mês) está fechado para pessoas físicas no momento. Se comprar um, use `sign.ps1`.

**C) Sem fazer nada.** O aviso diminui sozinho conforme mais pessoas baixam o mesmo arquivo. Você também pode enviar o `.exe` para análise em microsoft.com/wdsi/filesubmission.

## 5. Divulgar

- Poste as imagens `docs/img/promo-1-capa.png` e `promo-2-macros.png` com o link do site.
- Um vídeo curto (15–30 s) mostrando o F8 gravando e o F6 repetindo costuma funcionar bem.
- Lembre sempre que cada jogo tem regras próprias sobre macros.

## 6. Próximas versões

1. Mude a versão em `src/Pulso.cs` (`Version` e os atributos `AssemblyVersion`) e em `store/AppxManifest.xml` via `-Version`.
2. Rode `build.ps1`.
3. Escreva as novidades em `CHANGELOG.md`.
4. Crie a nova versão no GitHub e envie o `.msix` novo na Store.
