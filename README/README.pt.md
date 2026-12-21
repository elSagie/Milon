# Milon

[English](../README.md) · [العربية](README.ar.md) · [বাংলা](README.bn.md) · [Deutsch](README.de.md) · [Español](README.es.md) · [Français](README.fr.md) · [עברית](README.he.md) · [हिन्दी](README.hi.md) · [Bahasa Indonesia](README.id.md) · [Italiano](README.it.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [मराठी](README.mr.md) · **Português** · [Русский](README.ru.md) · [தமிழ்](README.ta.md) · [తెలుగు](README.te.md) · [Türkçe](README.tr.md) · [اردو](README.ur.md) · [Tiếng Việt](README.vi.md) · [简体中文](README.zh-CN.md)

**Milon** (palavra hebraica para “dicionário”) é um pequeno utilitário da bandeja do sistema do Windows. Com um clique,
ele traduz entre **quaisquer dois idiomas**, mostra um **dicionário de sinônimos** e **converte** preços e medidas
como a Calculadora do Windows. Sua interface está disponível em 21 idiomas.

Versão atual: **2.2.2** (veja o [CHANGELOG](../CHANGELOG.md)).

<img src="../design/snapshots/Bridge-light-translate.png" alt="Pop-up do Milon: 'happy' traduzido para o hebraico, estilo Ponte" width="440">

## Instalação

Baixe o **Milon-x.y-x64.msi** mais recente na página de [Releases](https://github.com/elSagie/Milon/releases) e execute-o.

* **Não precisa de administrador nem de .NET:** ele é instalado para o usuário atual em `%LocalAppData%\Programs\Milon`, com um atalho no menu Iniciar.
* **SmartScreen:** o instalador ainda não tem assinatura de código. Se o Windows SmartScreen exibir um aviso, escolha **Mais informações → Executar assim mesmo**.
* **Desinstalação:** use **Configurações → Aplicativos → Aplicativos instalados → Milon**. Isso também remove a entrada *Iniciar com o Windows*.

### Requisitos

* **Windows:** Windows 10 versão 1809 ou posterior, ou Windows 11, em um PC x64 ou ARM64.
* **.NET:** nada para instalar. Os instaladores e a versão da Microsoft Store incluem o runtime do .NET 10. Só para compilar a partir do código-fonte é necessário o SDK do .NET 10.
* **Conexão com a internet:** para traduções, sinônimos e taxas de câmbio. O conversor também funciona offline, com as últimas taxas baixadas.
* **Opcional:** a leitura de texto da tela (OCR) e as sugestões de ortografia usam o suporte integrado do Windows aos idiomas adicionados nas configurações de idioma do Windows.

## Uso

| Ação | Atalho padrão |
|---|---|
| Traduzir o texto selecionado | **Ctrl+F10** |
| Dicionário de sinônimos (no mesmo idioma) para o texto selecionado | **Ctrl+F11** |
| Traduzir a palavra sob o mouse | **Ctrl+clique direito** |
| Dicionário de sinônimos para a palavra sob o mouse | **Ctrl+Shift+clique direito** |
| Converter um número, preço ou medida | Os mesmos atalhos sobre, por exemplo, `$25`, `100 ₪`, `5 km`, `72°F` |
| Consulta manual | Clique com o botão esquerdo no ícone da bandeja, digite a palavra no quadro e pressione Enter |
| Conversor | Ícone da bandeja → **Conversor…**, ou a guia **Converter** no pop-up |

Os quatro atalhos podem ser alterados (ou desativados) em **Configurações** (ícone da bandeja → Configurações…, ou a
engrenagem no pop-up). As Configurações têm quatro guias: **Idiomas e atalhos**, **Comportamento e conversor**,
**Fontes de tradução** e **Sobre** (versão, links, fontes de dados e detalhes do sistema para copiar em um relatório de bug).

* A direção é automática: o texto em **Meu idioma** é traduzido para o **Outro idioma**, e o texto no Outro idioma
  (ou em qualquer terceiro idioma) é traduzido para Meu idioma. Veja [Idiomas](#languages).
* O **Modo de tradução** mostra a tradução, a transliteração (para escritas não latinas), os significados do dicionário
  (com retrotraduções), sinônimos no idioma de origem e, quando um dos lados é o inglês, sinônimos da tradução.
* O **Modo dicionário de sinônimos** mostra sinônimos no mesmo idioma, além de antônimos para o inglês e definições,
  quando disponíveis.
* Clique em qualquer palavra do pop-up para consultá-la. Use **←** (ou Alt+Left) para voltar e o alfinete para manter o pop-up aberto.
* Clique no **nome do idioma** em qualquer uma das metades do quadro para corrigir o idioma de origem ou traduzir para outro.
* O rodapé indica o serviço que respondeu (por exemplo, *Fonte da tradução: Google Translate*) e tem links que abrem o
  texto no Google Translate, no Morfix (quando há hebraico envolvido), no Thesaurus.com (inglês) ou no Wiktionary.

<a name="languages"></a>

## Idiomas

**Configurações → Idiomas** define o par de idiomas:

| Configuração | Padrão | Significado |
|---|---|---|
| **Meu idioma** | O idioma de exibição do Windows | Tudo o que você consulta e que não está em Meu idioma é traduzido para ele |
| **Traduzir para** | Inglês (quando Meu idioma é o inglês, escolha aqui o idioma que você quer) | O texto em Meu idioma é traduzido para este idioma |
| **Idioma do Milon** | Igual a Meu idioma | O idioma dos menus, do pop-up e das configurações |

* **Cobertura:** todos os idiomas compatíveis com o Google Translate (~130). 21 idiomas têm suporte completo: inglês,
  chinês, híndi, espanhol, árabe, francês, bengali, português, russo, indonésio, urdu, alemão, japonês, marati, télugo,
  turco, tâmil, vietnamita, coreano, italiano e hebraico. Suporte completo significa detecção ajustada, uma fonte do
  Windows para a escrita e uma tradução da interface.
* **A detecção é local e instantânea:** a escrita (hebraica, cirílica, devanágari, kana…) resolve a maioria dos casos.
  Idiomas que compartilham a mesma escrita são diferenciados por suas letras típicas e pelas palavras mais comuns
  (`¿Dónde está?` é espanhol). Quando não fica claro (uma única palavra como `casa`), o Google detecta o idioma na mesma
  solicitação. Só se o texto estiver no idioma de destino é que ele é enviado mais uma vez, no sentido contrário.
* **O que você recebe em cada par:** com o inglês de um dos lados, você recebe o dicionário completo, sinônimos dos dois
  lados e definições. Pares sem inglês (por exemplo, espanhol → japonês) recebem a tradução e sinônimos no idioma de
  origem. Para esses sinônimos, o Milon faz uma solicitação extra para o inglês, em paralelo, para que o pop-up não
  fique mais lento, mas isso consome a cota gratuita do Google um pouco mais rápido. Antônimos existem apenas em inglês.
* **Da direita para a esquerda:** textos em hebraico, árabe, urdu, persa e outros idiomas escritos da direita para a
  esquerda são exibidos da direita para a esquerda. Com a interface em hebraico, árabe ou urdu, todo o pop-up e a janela
  de Configurações são espelhados.
* **Traduções da interface:** o texto em inglês é a fonte; os outros 20 idiomas são traduções automáticas
  (`i18n\<code>.json`) e estão abertos a revisão. Os nomes das moedas vêm do Windows e permanecem em inglês.
* Esta página foi traduzida do [README em inglês](../README.md), que é a versão de referência.

## Conversor

A guia **Converter** funciona como os conversores da Calculadora do Windows, com as mesmas 13 categorias:
Moeda, Volume, Comprimento, Peso e massa, Temperatura, Energia, Área, Velocidade, Tempo, Potência, Dados, Pressão e Ângulo.

* **Detecção automática:** usar um atalho sobre um número abre o conversor em vez do tradutor.
  A unidade ou moeda ao lado do número é reconhecida pelo símbolo, código da moeda ou nome comum: `$`, `€`, `₪`, `ש"ח`, `USD`, `km`, `ק"מ`, `kg`, `קילו`, `°F`, `GB`, `mph` e outras.
  * **Preços** são convertidos para a sua moeda local, e da moeda local para USD.
  * **Medidas** são convertidas para o equivalente métrico/imperial (km → milhas, °C → °F, kg → lb...).
  * **Um número sem unidade** usa a última categoria e as últimas unidades que você escolheu, como faz a Calculadora.
* **Painel:** escolha a categoria e as unidades de origem e de destino, digite um valor, inverta as unidades e veja o
  valor em todas as outras unidades (ou nas moedas mais populares). Clique em um valor para torná-lo a unidade de
  destino. Ctrl+C ou o botão de copiar copia o resultado.
* **Taxas nos dois sentidos:** o resultado mostra `1 USD = 3.3244 ILS` e o valor mostra o inverso, `1 ILS = 0.3008 USD`
  (arredondado para 4 casas decimais).
* **Taxas de câmbio:** como na Calculadora, elas são atualizadas automaticamente uma vez por dia. Clique em
  **Atualizar taxas** para atualizá-las agora. As últimas taxas ficam em cache em `%APPDATA%\Milon\rates.json`,
  então a conversão de moedas também funciona offline.
* **Configurações → Comportamento e conversor:** define a moeda local (padrão: a moeda da sua região do Windows) e
  permite desativar a detecção automática de números.

## Estilos de pop-up

O pop-up mostra a palavra consultada e sua tradução lado a lado, em um único quadro dividido.
No conversor, o quadro contém o valor e o resultado, e o selo no meio inverte as unidades.
Frases longas são empilhadas: a origem em cima e a tradução embaixo. As palavras nas listas abaixo do quadro têm a
mesma cor da metade do quadro a cujo idioma pertencem.

**Configurações → Estilo do pop-up** oferece quatro visuais, cada um em versão clara e escura:

| Estilo | Visual |
|---|---|
| **Ponte** (padrão) | Dois blocos coloridos, verde-azulado para a origem e violeta para o destino, unidos por um selo com uma seta |
| **Página do dicionário** | Tons de papel, verbetes com serifa, uma moldura de linha dupla com um divisor fino |
| **Bilhete** | Um canhoto de bilhete com picote tracejado, entalhes, um carimbo inclinado `EN → HE` e um cabeçalho preto |
| **Clássico** | O visual simples da versão 1.0: palavra acima da tradução, sem blocos, etiquetas nem logotipo, e chips de palavras neutros |

| Ponte | Página do dicionário | Bilhete | Clássico |
|---|---|---|---|
| <img src="../design/snapshots/Bridge-light-translate.png" width="200"> | <img src="../design/snapshots/Dictionary-light-translate.png" width="200"> | <img src="../design/snapshots/Ticket-light-translate.png" width="200"> | <img src="../design/snapshots/Classic-light-translate.png" width="200"> |
| <img src="../design/snapshots/Bridge-dark-convert.png" width="200"> | <img src="../design/snapshots/Dictionary-dark-convert.png" width="200"> | <img src="../design/snapshots/Ticket-dark-convert.png" width="200"> | <img src="../design/snapshots/Classic-dark-convert.png" width="200"> |

* **Mais capturas de tela:** todos os estilos, visualizações e temas estão em [`design/snapshots`](../design/snapshots).
  Abra `design\snapshots.html` localmente para ver uma galeria alternável.
* **Para gerá-las novamente:** execute `Milon.exe --selftest --offline --snapshots design\snapshots`.
* **Protótipo original:** `design\popup-mockup.html`.

## Modo escuro

**Configurações → Tema** oferece **Sistema** (padrão), **Claro** ou **Escuro**.
Com **Sistema**, o aplicativo segue o Windows (*Configurações → Personalização → Cores → Escolha o modo de aplicativo padrão*)
e muda na hora quando você altera essa opção.

* **Pop-up:** cada estilo de pop-up tem sua própria paleta clara e escura.
* **Janela de Configurações:** usa o tema nativo do Windows 11 (Fluent) do WPF, com barra de título escura.
* **Menu da bandeja:** usa o modo de cores do sistema do WinForms.

## Como o texto é capturado

1. **UI Automation**: lê a seleção ou a palavra sob o cursor diretamente (Word, Edge, Bloco de Notas, a maioria dos aplicativos modernos), sem efeitos colaterais.
   Também lê o texto de links, botões e rótulos. Os navegadores (Chrome, Edge, Firefox, aplicativos Electron) só montam
   seus dados de acessibilidade quando são consultados pela primeira vez; por isso, se um navegador ainda não tiver
   nada, o Milon pergunta de novo após um instante.
2. **Ctrl+C** (atalho de teclado): copia a seleção e depois restaura a sua área de transferência. Essa etapa é ignorada em terminais, onde Ctrl+C interromperia o programa em execução.
3. **OCR** (opcional, ativado por padrão): lê a palavra na tela com o OCR integrado do Windows, executado no próprio
   dispositivo, para texto em imagens, PDFs digitalizados e aplicativos que não expõem seu texto. A área da tela ao
   redor do cursor é capturada no momento em que você pressiona o atalho e mantida apenas na memória. O OCR só é
   executado quando as etapas acima não encontram nada e leva cerca de 10–50 ms.
   Ele lê os idiomas cujo OCR do Windows está instalado (inglês e a maioria dos idiomas europeus, russo, chinês,
   japonês, coreano…); o Windows não tem OCR para hebraico, tailandês nem escritas índicas, e o texto que o Windows não
   consegue ler é ignorado em vez de adivinhado.
4. **Clique duplo** (somente no atalho do mouse, opcional): seleciona a palavra sob o cursor e depois a copia. Essa etapa é ignorada em botões, links (incluindo texto dentro de um link), itens de lista e no Explorador de Arquivos.

Quando nada é encontrado, uma linha descrevendo o que estava sob o cursor (nunca o texto em si) é gravada em `error.log`, para ajudar a diagnosticar aplicativos que o Milon não consegue ler.

<a name="data-sources"></a>

## Fontes de dados

* Tradução, dicionário, sinônimos e definições vêm do endpoint web do Google Translate (gratuito, sem chave).
* Sinônimos e antônimos extras em inglês vêm do [Datamuse](https://www.datamuse.com/api/) (gratuito, sem chave).
* Os sinônimos em outros idiomas são derivados de palavras que compartilham significados em inglês com a palavra
  consultada (o modo dicionário de sinônimos também expande a busca pelos dois principais significados em inglês).
* As taxas de câmbio vêm do [ExchangeRate-API](https://www.exchangerate-api.com) (`open.er-api.com`, gratuito, sem chave, atualizado diariamente).
  O [fawazahmed0/currency-api](https://github.com/fawazahmed0/exchange-api) é a alternativa de reserva.
  Os fatores de conversão de unidades são integrados ao programa e correspondem aos da Calculadora do Windows.

### Quando o Google Translate limita as solicitações

O endpoint web gratuito do Google não é oficial e restringe endereços IP com muito tráfego (escritórios costumam
compartilhar um só), então esse limite não pode ser aumentado.
As [cotas do Cloud Translation](https://cloud.google.com/translate/quotas) se aplicam apenas à API Cloud Translation paga,
baseada em chave, que não tem dados de dicionário nem de sinônimos. Em vez disso, o Milon lida com o limite:

* **Cache:** as consultas são guardadas em `%APPDATA%\Milon\cache.json` (até 1,500 entradas, por 30 dias), para que
  palavras repetidas não acionem o Google novamente. O modo dicionário de sinônimos faz no máximo 3 solicitações por palavra.
* **Pausa:** depois que o Google recusa, o Milon para de consultá-lo por 2 minutos (tempo que dobra, até 30 minutos,
  enquanto ele continuar recusando).
* **Fontes de reserva**, usadas automaticamente nesta ordem:
  1. **Azure Translator**, se você adicionar sua própria chave em **Configurações → Fontes de tradução**.
     O nível gratuito F0 inclui 2 milhões de caracteres por mês. Ele traduz todos os idiomas; as consultas de dicionário
     funcionam entre o inglês e cerca de 50 idiomas. Você também pode tornar o Azure a fonte principal.
  2. **[Wiktionary](https://en.wiktionary.org)** por meio do [freedictionaryapi.com](https://freedictionaryapi.com)
     (gratuito, sem chave, 1,000 solicitações por hora) para palavras isoladas e frases curtas quando um dos lados é o
     inglês: significados em inglês de palavras de outros idiomas, e definições, sinônimos e traduções em inglês.
     Palavras flexionadas (por exemplo, `casas`) são consultadas pela forma base.
     O conteúdo do Wiktionary está sob a licença [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/); o pop-up tem um link para a página de origem.
  3. **[MyMemory](https://mymemory.translated.net)** (gratuito, sem chave) para frases, para pares sem inglês e para
     palavras que o Wiktionary não consegue traduzir. Ele permite 5,000 caracteres por dia, ou 50,000 se você informar
     um endereço de e-mail nas Configurações.
* O rodapé do pop-up mostra qual fonte respondeu (por exemplo, *Fontes de tradução: Wiktionary · MyMemory*). Você só recebe um erro se todas as fontes falharem.

#### Como obter uma chave gratuita do Azure Translator

1. No [portal do Azure](https://portal.azure.com), escolha **Create a resource → Translator**.
2. Escolha o nível de preço **Free F0** e uma região (ou Global).
3. Abra a página **Keys and Endpoint** do recurso e copie a **Key 1** e o **Location/Region**.
4. Cole-os em **Configurações → Fontes de tradução** e clique em **Testar chave**.

A chave é armazenada criptografada para o seu usuário do Windows (DPAPI), e não como texto simples.

## Compilar a partir do código-fonte

Requer o SDK do .NET 10 no Windows 10/11.

```powershell
dotnet build -c Release
.\bin\Release\net10.0-windows10.0.19041.0\Milon.exe              # starts in the tray
.\bin\Release\net10.0-windows10.0.19041.0\Milon.exe --selftest   # parser, conversion, OCR and live API checks
.\build-installer.ps1                                # dist\Milon-<version>-x64.msi
```

* **`build-installer.ps1`:** verifica as tabelas de strings da interface, publica um `Milon.exe` autocontido em arquivo
  único, executa o autoteste offline e compila o MSI.
  O MSI é gerado com o [WiX Toolset](https://wixtoolset.org) v5, que o `dotnet build` baixa automaticamente.
  Os arquivos-fonte do instalador ficam em `installer\`. O ícone do aplicativo `assets\Milon.ico` é desenhado por
  `IconFactory.cs`; depois de alterar o design, recrie-o com `Milon.exe --export-icon assets\Milon.ico` (ou exclua-o e
  execute o script novamente).
* **CI:** o GitHub Actions compila o MSI a cada push para `main` (veja `.github/workflows/ci.yml`).
* **Lançamento de versões:** aumente `<Version>` em `Milon.csproj`, atualize `CHANGELOG.md`, `README.md` e os READMEs
  traduzidos em `README\`, compile e depois execute `gh release create vX.Y dist\Milon-X.Y-x64.msi`. MSIs mais novos
  atualizam as instalações anteriores no mesmo local.
* **Autoteste:** também renderiza fora da tela todos os estilos de pop-up, além do pop-up e de todas as guias das
  Configurações nos 21 idiomas da interface (verificando se nada fica cortado e se os seletores de unidade do conversor
  ficam alinhados). `--snapshots <folder>` salva essas imagens como PNGs.
* **Strings da interface:** o texto visível para o usuário é escrito em inglês dentro de `L.T("…")` / `L.F("…", args)`
  (veja `Localization.cs`). Depois de adicionar ou alterar strings, execute `./i18n/Update-Strings.ps1 -Translate`: ele
  atualiza o catálogo em inglês (`i18n\en.json`) e traduz automaticamente as novas strings para os outros 20 idiomas
  (marcadas com `"reviewed": false`). Sem `-Translate`, ele apenas informa o que está faltando; `-Check` faz a
  compilação falhar quando uma tabela está desatualizada.

### Arquivos

* **Log do autoteste:** `%APPDATA%\Milon\selftest.log` (adicione `--offline` para pular as verificações de rede).
* **Configurações e erros:** `%APPDATA%\Milon\settings.json` e `error.log` na mesma pasta.
* **Cache de consultas:** `%APPDATA%\Milon\cache.json`. Pode ser excluído com segurança.
* **Atualização a partir do Instant Translator:** as configurações da antiga pasta `%APPDATA%\InstantTranslator` são copiadas na primeira inicialização.

## Limitações conhecidas

* Aplicativos executados como administrador não podem ser lidos, a menos que o Milon também seja executado como administrador.
* Textos em escritas sem OCR do Windows (hebraico, tailandês, escritas índicas…) não podem ser lidos dentro de imagens e de PDFs compostos só de imagens.
* O reconhecimento de unidades cobre símbolos comuns, códigos de moeda e grafias de unidades. Use as listas suspensas para o que não for reconhecido.
* Pares sem inglês não têm entradas de dicionário (o Google não as fornece) e, quando o Google limita as solicitações,
  recebem apenas uma tradução do MyMemory.
* As traduções da interface que não são em inglês são automáticas; correções são bem-vindas.

## Próximos passos

* Instalador com assinatura de código

## Licença

[MIT](../LICENSE). O Milon envia o texto que você consulta ao Google Translate e ao Datamuse (e, quando necessário, ao
Azure Translator, ao freedictionaryapi.com e ao MyMemory) e baixa as taxas de câmbio dos serviços listados em
[Fontes de dados](#data-sources). Aplicam-se os termos desses serviços. Os dados de dicionário do Wiktionary são
licenciados sob CC BY-SA 4.0.
