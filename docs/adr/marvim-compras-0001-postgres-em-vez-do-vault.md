# Listas de Compras em Postgres, não no vault do Obsidian

O resto do sistema Marvim grava tudo como notas no vault do Obsidian, inclusive as Listas de Compras da Semana e do Mês. O MarvimCompras guarda as Listas de Compras e os Itens num Postgres (a instância que o usuário já mantém rodando), acessado pelo EF Core com migrations.

Escolhemos um banco porque as listas são dinâmicas e consultadas e alteradas a cada mensagem e a cada toque nos botões; editar markdown para isso é frágil. Postgres em vez de SQLite porque o usuário prefere e porque comporta mais de um usuário se a família entrar depois; o EF Core mantém a troca para SQLite barata se o Postgres pesar.

**Consequência:** as listas não aparecem no Obsidian. Se isso for preciso, vira uma exportação, não a fonte de verdade.
