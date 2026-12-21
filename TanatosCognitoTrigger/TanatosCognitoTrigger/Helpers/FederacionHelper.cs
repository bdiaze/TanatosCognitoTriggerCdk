using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace TanatosCognitoTrigger.Helpers {
	internal static class FederacionHelper {
		public static JsonElement ProcesarFederacion(JsonElement root) {
			JsonObject evento = JsonNode.Parse(root.GetRawText())!.AsObject();

			JsonObject request = evento["request"]!.AsObject();
			JsonObject response = evento["response"]!.AsObject();

			JsonObject attributes = request["attributes"]!.AsObject();

			string providerType = request["providerType"]!.GetValue<string>();

			// Obtener atributos según el tipo de proveedor.
			JsonObject atributosProveedor = providerType switch {
				"SAML" => attributes["samlResponse"] as JsonObject ?? [],
				_ => CombinarAtributos(attributes)
			};

			// Asignar valor por defecto al apellido.
			if (atributosProveedor["family_name"] is not JsonValue apellidoValue || !apellidoValue.TryGetValue<string>(out string? apellido) || string.IsNullOrWhiteSpace(apellido)) {
				atributosProveedor["family_name"] = "N/A";
			}

			// Construir los atributos que Cognito almacenará.
			JsonObject atributosMapeados = [];
			foreach (KeyValuePair<string, JsonNode?> attribute in atributosProveedor) {
				atributosMapeados[attribute.Key] = attribute.Value?.DeepClone();
			}
			response["userAttributesToMap"] = atributosMapeados;

			// Devolver el evento completo.
			using JsonDocument? document = JsonDocument.Parse(evento.ToJsonString());
			return document.RootElement.Clone();
		}

		private static JsonObject CombinarAtributos(JsonObject attributes) {
			JsonObject resultado = [];

			foreach (string source in new[] { "userInfo", "idToken" }) {
				if (attributes[source] is not JsonObject sourceAttributes)
					continue;

				foreach (KeyValuePair<string, JsonNode?> attribute in sourceAttributes) {
					resultado[attribute.Key] = attribute.Value?.DeepClone();
				}
			}

			return resultado;
		}
	}
}
