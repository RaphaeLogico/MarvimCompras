# MarvimCompras

Bot de Telegram em que o usuário mantém listas de compras criadas na hora, uma por lugar ou assunto, e adiciona Itens a elas por mensagem.

## Language

**Lista de Compras**:
Um conjunto nomeado de Itens a comprar, geralmente de uma loja ou assunto (por exemplo "papelaria"). Passa a existir na primeira mensagem que usa o seu nome e nunca é concluída: é reaproveitada a cada ida à loja.
_Avoid_: loja, lista, carrinho, rancho

**Nome da Lista**:
O identificador de uma Lista de Compras, escrito como comando na mensagem (`/papelaria`). Só minúsculas, números e `_`; os nomes dos comandos do próprio bot são reservados.
_Avoid_: comando, tag, categoria

**Item**:
Uma coisa a comprar dentro de uma Lista de Compras, pendente ou já comprada. A quantidade, quando houver, faz parte do texto do Item.
_Avoid_: produto, linha, entrada

**Mensagem de Voz**:
Um áudio gravado no microfone do Telegram e enviado ao bot para adicionar Itens. Não é um arquivo de áudio enviado como documento nem uma vídeo-mensagem.
_Avoid_: áudio (sozinho), gravação, voice
