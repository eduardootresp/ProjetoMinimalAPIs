-Configuração de CORS

-Por que essa política existe?
Por padrão os navegadores aplicam a política de mesma origem por motivos de segurança. Para evitar que um site malicioso faça 
requisições JavaScript para a nossa API a fim de roubar dados de usuários por exemplo.

Para permiri que nosso frontend legítimo consuma a API precisamos configurar o CORS. Por isso criei uma lista estrita de origens permitidas diretamente no appsetting.json.

-Para testar
Para testar use ferramentas como POSTMAN. Http do VsCode não sofrem restrições do CORS, pois eles não são navegadores.
Eles ignoraram essa política de segurança.

-Testar no Navegador:

1. Crie um arquivo simples chamado `teste-cors.html` no seu computador:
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


*Este projeto implementa uma estratégia roobusta de observabilidade e resiliência, utilizando o "ILogger" nativo do .NET:

1- **Log de Inicialização** A API registra um evento de informação ao iniciar, indicando um ambiente de execução.
2- **Log Estruturado  Seguro** Operações relevantes (Criação de um usuário) geram logs com propriedades nomeadas (ex: '{UserId}', '{Email}'). **Importante:** Senhas, hashes ou tokens nunca são registrados nos logs,
prevenindo vazamento de dados sensíveis em ferramentas de monitoramento.
3- **Tratamento Global de Exceções:** o 'GlobalExecptionHandler' intercepta qualquer exceção não tratada ('500 Internal Server Errror').
Ele registra o detalhe completo do erro (com Stack Trace) *apenas* no log do servidor, enquanto retorna ao cliente uma resposta JSON padronizada e genérica ('Error Response'), sem expor detalhes internos do sistema.
4- **Códigos HTTP Coerentes:** A API retorna '400' para falhas de validação de DTO, '404' para recursos inexistentes, '409' para conflitos de regra de negócio (e-mail duplicado) e '500' para falhas inesperadas do servidor.

*Este projeto implementa dados em memória, que serão perdidos quando a aplicação reiniciar. Servindo de teste para aplicação em servidores.
1- **ConcurrentDictionary<Guid, Usuario>**, utilizando essa ferramenta para considerar requisições concorrentes.

*Este projeto implementa o arquivo **ApiUsuariois.htt** para testar as requisições que estão em ordem conforme pedido nas orientações do projeto. Para criar o primeiro Id-Guid é necessário fazer o passo 1. Requisição POST, os demais vão se basear nessa informação para poder concluir com êxito as requisições seguintes, como GET, PUT e PATCH.