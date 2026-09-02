using System;
using System.Collections.Generic;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using TanatosCognitoTrigger.Entities;
using TanatosCognitoTrigger.Helpers;

namespace TanatosCognitoTrigger.Repositories {
	internal class PerfilDao(VariableEntornoHelper variableEntorno, ParameterStoreHelper parameterStore, SecretManagerHelper secretManagerHelper, ClientCredentialsHelper clientCredentialsHelper) {
		private readonly string[] _cognitoTriggerScopes = [
			"api/perfil.read.all",
			"api/perfil.write.all",
			"api/suscripciones.read.all",
			"api/suscripciones.write.all",
			"api/sistema.read.public",
		];

		private readonly Lazy<Task<ApiConfig>> _config = new(() => InicializarApiConfig(variableEntorno, parameterStore, secretManagerHelper));

		private static async Task<ApiConfig> InicializarApiConfig(VariableEntornoHelper variableEntorno, ParameterStoreHelper parameterStore, SecretManagerHelper secretManagerHelper) {
			Task<string> taskParametro = parameterStore.ObtenerParametro(variableEntorno.Obtener("ARN_PARAMETER_TANATOS_API_URL"));
			Task<string> taskSecreto = secretManagerHelper.ObtenerSecreto(variableEntorno.Obtener("ARN_SECRET_TANATOS_API"));

			await Task.WhenAll(taskParametro, taskSecreto);
			string baseUrl = taskParametro.Result;
			Dictionary<string, string> secretos = JsonSerializer.Deserialize<Dictionary<string, string>>(taskSecreto.Result)!;

			return new ApiConfig {
				BaseUrl = baseUrl,
				CognitoBaseUrl = secretos["CognitoBaseUrl"],
				CognitoTriggerClientId = secretos["CognitoTriggerUserPoolClientId"],
				CognitoTriggerClientSecret = secretos["CognitoTriggerUserPoolClientSecret"],
			};
		}

		public async Task ConfiguracionInicial(string userName) {
			ApiConfig config = await _config.Value;

			using HttpClient client = new(new RetryHandler(new HttpClientHandler()));
			client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await clientCredentialsHelper.ObtenerAccessToken(
				config.CognitoBaseUrl,
				config.CognitoTriggerClientId,
				config.CognitoTriggerClientSecret,
				_cognitoTriggerScopes
			));

			EntPerfilConfiguracionInicial entrada = new() {
				UserName = userName
			};

			HttpResponseMessage response = await client.PostAsync(config.BaseUrl + "/Perfil/ConfiguracionInicial", new StringContent(JsonSerializer.Serialize(entrada), Encoding.UTF8, "application/json"));
			response.EnsureSuccessStatusCode();
		}

		public async Task EnviarCodigoVerificacion(string? nombre, string correoElectronico, string codigoEncriptado, TipoCodigoVerificacion tipoCodigoVerificacion) {
			ApiConfig config = await _config.Value;

			using HttpClient client = new(new RetryHandler(new HttpClientHandler()));
			client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await clientCredentialsHelper.ObtenerAccessToken(
				config.CognitoBaseUrl,
				config.CognitoTriggerClientId,
				config.CognitoTriggerClientSecret,
				_cognitoTriggerScopes
			));

			EntPerfilEnviarCodigoVerificacion entrada = new() {
				Nombre = nombre,
				CorreoElectronico = correoElectronico,
				CodigoEncriptado = codigoEncriptado,
				TipoCodigo = tipoCodigoVerificacion
			};

			HttpResponseMessage response = await client.PostAsync(config.BaseUrl + "/Perfil/EnviarCodigoVerificacion", new StringContent(JsonSerializer.Serialize(entrada), Encoding.UTF8, "application/json"));
			response.EnsureSuccessStatusCode();
		}
	}
}
