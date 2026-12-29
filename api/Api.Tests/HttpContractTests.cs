using System.Reflection;
using Api.Common;
using Api.Http;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Api.Tests;

[TestClass]
public sealed class HttpContractTests
{
	[TestMethod]
	public void HttpFunctionsMatchContractsAndDeclareOneAccessPolicy()
	{
		Dictionary<string, Type> contracts = typeof(Endpoints).GetFields(BindingFlags.Public | BindingFlags.Static)
			.Where(field => field.FieldType.IsGenericType)
			.ToDictionary(field => (string)field.FieldType.GetProperty("Name")!.GetValue(field.GetValue(null))!,
				field => field.FieldType);

		HashSet<string> deployed = [];
		foreach (Type controller in typeof(BaseController).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(BaseController))))
		{
			foreach (MethodInfo method in controller.GetMethods())
			{
				if (method.GetCustomAttribute<FunctionAttribute>() is not FunctionAttribute function) continue;
				ParameterInfo[] parameters = method.GetParameters();
				if (!parameters.Any(p => p.IsDefined(typeof(HttpTriggerAttribute)))) continue;
				if (controller == typeof(AuthController))
					Assert.AreEqual(function.Name == Routes.AuthCheck.Name, method.IsDefined(typeof(AuthRequiredAttribute)), function.Name);

				Assert.IsTrue(deployed.Add(function.Name), function.Name);
				if (controller != typeof(AuthController) && controller != typeof(AliveController))
				{
					AuthRequiredAttribute? auth = method.GetCustomAttribute<AuthRequiredAttribute>();
					Assert.IsNotNull(auth, function.Name);
					Assert.AreEqual(controller != typeof(ModeratorController), auth.Allows(PlayerRole.None), function.Name);
					Assert.IsTrue(auth.Allows(PlayerRole.Moderator) && auth.Allows(PlayerRole.Admin), function.Name);
				}
				Assert.IsTrue(contracts.ContainsKey(function.Name), function.Name);
				Type[] types = contracts[function.Name].GetGenericArguments();
				Type request = parameters.SingleOrDefault(p => p.IsDefined(typeof(FromBodyAttribute)))?.ParameterType ?? typeof(Empty);
				Type response = method.ReturnType;
				if (response.IsGenericType && response.GetGenericTypeDefinition() == typeof(Task<>))
					response = response.GetGenericArguments()[0];

				Assert.AreEqual(types[0], request, function.Name);
				Assert.AreEqual(types[1], response, function.Name);
			}
		}
		CollectionAssert.AreEquivalent(contracts.Keys.ToArray(), deployed.ToArray());
	}
}
