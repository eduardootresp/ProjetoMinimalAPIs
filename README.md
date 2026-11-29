# Projeto Minimal API de Usuários

API em ASP.NET Core Minimal API para gerenciamento de usuários em memória.

## Pré-requisitos

- .NET SDK 10.0 ou superior
- Editor, terminal ou IDE compatível com ASP.NET Core
- Recomendado: extensão "REST Client' e 'Live Server' para VS Code

## Como executar

Na raiz do projeto:

```bash
dotnet restore
dotnet run
```

Por padrão, a URL HTTP configurada em `Properties/launchSettings.json` é `http://localhost:5281`.

Use `http://localhost:5281/api/v1/` para verificar se a API iniciou. O arquivo `ApiUsuarios.http` contém exemplos para todas as operações CRUD.

## Estrutura do projeto

- `Program.cs`: configuração da aplicação, serviços, CORS e registro das rotas.
- `Endpoints/`: definição dos endpoints da API.
- `DTOs/`: objetos de entrada e saída usados nas requisições.
- `Models/`: entidade `Usuario`.
- `Service/`: regras de negócio e persistência em memória.
- `Filters/`: auditoria das operações.
- `Middlewares/`: registro de tempo das requisições e envelope JSON das respostas.
- `Properties/launchSettings.json`: perfis e portas de execução.
- `appsettings.json`: configuração de CORS e logs.
- `ApiUsuarios.http`: exemplos de requisições.
- `TesteFrontend/teste-cors.html`: página simples para testar CORS no navegador.

## Decisões técnicas

- Minimal API com endpoints organizados por métodos de extensão.
- Dados armazenados em `ConcurrentDictionary<Guid, Usuario>`, permitindo acesso concorrente em memória.
- Senhas protegidas com `IPasswordHasher<Usuario>` e nunca expostas nos logs.
- Respostas JSON padronizadas em `snake_case`.
- CORS configurado por lista de origens permitidas em `appsettings.json`.
- Middlewares e filtros fornecem medição de duração, logs e envelope de resposta.
- Middlewares do pipeline interceptam exceções não tratadas e retornam uma resposta genérica ao cliente.

## Limitações conhecidas

- Os dados existem apenas na memória do processo e são perdidos ao reiniciar a API.
- Não há banco de dados ou persistência externa.
- Não há autenticação ou autorização de usuários das requisições.
- O projeto é destinado a estudo e validação local; não deve ser usado como API de produção sem mecanismos adicionais de segurança e persistência.
- A execução em vários processos não compartilha os dados em memória.

###################################################################

Pedido em:
### 2.3. Proteção da senha
-Diferença entre Hash e Criptografia
A principal diferença é que hash é ireversível e focado na integridade, enquanto a criptografia é reversível e focada em confidencialidade, para poder esconder e ler depois.


Pedido em:
### 2.7. JSON, serialização e respostas
-Medição de `tempo_da_resposta`

O campo `tempo_da_resposta` representa a duração aproximada do processamento da requisição no servidor. Ele é medido com um `Stopwatch`: a contagem começa ao entrar no middleware responsável pelo envelope da resposta e é interrompida assim que a execução dos middlewares/endpoints seguintes é concluída. O valor exibido corresponde aos milissegundos decorridos nesse intervalo.

Essa medida não inclui o tempo de rede até o cliente nem a criação e o envio final do JSON do envelope pelo servidor. Também pode variar entre requisições devido a carga, concorrência e outras condições da execução.


Pedido em:
### 2.8. CORS e configuração externa
-Configuração de CORS

-Por que essa política existe?
Por padrão os navegadores aplicam a política de mesma origem por motivos de segurança. Para evitar que um site malicioso faça 
requisições JavaScript para a nossa API a fim de roubar dados de usuários por exemplo.

Para permirtir que nosso frontend legítimo consuma a API precisamos configurar o CORS. Por isso criei uma lista estrita de origens permitidas diretamente no appsetting.json.

-Para testar
Para testar use ferramentas como POSTMAN ou recomendado use o Live Server. Http do VsCode não sofrem restrições do CORS, pois eles não são navegadores.
Eles ignoraram essa política de segurança.

-Testar no Navegador:

1. Crie um arquivo simples chamado `teste-cors.html` no seu computador ou pode usar o já criado neste projeto: 
### ATENÇÃO ###
-Este projeto já implementa na pasta TesteFrontend/teste-cors.html. Recomendo utilizar a extensão: "Live Server" para executar
```html
   <!DOCTYPE html>
   <html>
       <body>
       <h2>Teste de CORS</h2>
       <button onclick="testarApi()">Chamar API</button>
       <pre id="resultado"></pre>

       <script>
           async function testarApi() {
               try {
                   // Substitua pela URL real da sua API rodando localmente
                   const response = await fetch('http://localhost:5281/api/v1/usuarios');
                   const data = await response.json();
                   document.getElementById('resultado').innerText = JSON.stringify(data, null, 2);
               } catch (error) {
                   document.getElementById('resultado').innerText = 'Erro de CORS ou rede: ' + error.message;
               }
           }
       </script>
   </body>
   </html>
```

Pedido em:
### 2.10. Armazenamento e assincronismo
### ATENÇÃO!! ###
**ConcurrentDictionary<Guid, Usuario>**, utilizando essa ferramenta para considerar requisições concorrentes.
-Este projeto implementa dados em memória, que serão perdidos quando a aplicação reiniciar. Servindo de teste para aplicação em servidores.


Pedido em:
### 3. Funcionalidades opcionais (aprofundamento)
-Instruções de execução de testes do arquivo .http
### ATENÇÃO ###
-Recomendação de usar a extensão "REST Client"

*Este projeto implementa o arquivo **ApiUsuariois.http** para testar as requisições que estão em ordem conforme pedido nas orientações do projeto. Para criar o primeiro Id-Guid é necessário fazer o passo 1. Requisição POST, os demais vão se basear nessa informação para poder concluir com êxito as requisições seguintes, como GET, PUT e PATCH.
### ATENÇÃO ###
Dessa forma orientamos ao usuário para seguir a ordem de requisições atenciosamente enumeradas para o bom funcionamento e verificação de todos os pontos solicitados.


Pedido em:
## 7. Entregáveis
-Explicação breve de como as senhas são protegidas, de como o tempo de resposta é medido e da política de CORS.

*Este projeto implementa uma estratégia robusta de observabilidade e resiliência, utilizando o "ILogger" nativo do .NET:

1- **Log de Inicialização** A API registra um evento de informação ao iniciar, indicando um ambiente de execução.
2- **Log Estruturado  Seguro** Operações relevantes (Criação de um usuário) geram logs com propriedades nomeadas (ex: '{UserId}', '{Email}'). **Importante:** **Senhas**, hashes ou tokens nunca são registrados nos logs,
prevenindo vazamento de dados sensíveis em ferramentas de monitoramento.
3- **Tratamento Global de Exceções:** o 'GlobalExecptionHandler' intercepta qualquer exceção não tratada ('500 Internal Server Errror').
Ele registra o detalhe completo do erro (com Stack Trace) *apenas* no log do servidor, enquanto retorna ao cliente uma resposta JSON padronizada e genérica ('Error Response'), sem expor detalhes internos do sistema.
4- **Códigos HTTP Coerentes:** A API retorna '400' para falhas de validação de DTO, '404' para recursos inexistentes, '409' para conflitos de regra de negócio (e-mail duplicado) e '500' para falhas inesperadas do servidor.
