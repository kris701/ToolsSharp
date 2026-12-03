using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Helvion.CargoBI.API.Filters
{
	/// <summary>
	/// Filter to visibly show what methods are accessible in Swagger
	/// </summary>
	public class AuthorizeCheckOperationFilter : IOperationFilter
	{
		public void Apply(OpenApiOperation operation, OperationFilterContext context)
		{
			if (context.MethodInfo.DeclaringType is null)
				return;

			var hasAuthorize = context.MethodInfo.DeclaringType.GetCustomAttributes(true).OfType<AuthorizeAttribute>().Any()
						|| context.MethodInfo.GetCustomAttributes(true).OfType<AuthorizeAttribute>().Any();

			if (hasAuthorize)
			{
				var requiredScopes = context.MethodInfo
					.GetCustomAttributes(true)
					.OfType<AuthorizeAttribute>()
					.Select(attribute => attribute.Policy!)
					.Distinct()
					.ToList();

				if (operation.Responses == null)
					operation.Responses = new OpenApiResponses();

				operation.Responses.Add("401", new OpenApiResponse { Description = "Unauthorized" });
				// operation.Responses.Add("403", new OpenApiResponse { Description = "Forbidden" });

				var jwtBearerScheme = new OpenApiSecuritySchemeReference("Bearer", context.Document);

				operation.Security =
				[
					new OpenApiSecurityRequirement
					{
						[jwtBearerScheme] = requiredScopes
					}
				];
			}
		}
	}
}
