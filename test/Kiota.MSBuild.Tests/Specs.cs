namespace Kiota.MSBuild.Tests;

/// <summary>OpenAPI documents used by the integration tests.</summary>
internal static class Specs
{
    /// <summary>v1: a single <c>Pet</c> schema.</summary>
    public const string PetsOnly = """
        openapi: 3.0.0
        info:
          title: Petstore
          version: "1.0.0"
        servers:
          - url: https://petstore.example.com/api
        paths:
          /pets:
            get:
              operationId: listPets
              responses:
                "200":
                  description: ok
                  content:
                    application/json:
                      schema:
                        type: array
                        items:
                          $ref: "#/components/schemas/Pet"
        components:
          schemas:
            Pet:
              type: object
              properties:
                id: { type: integer, format: int64 }
                name: { type: string }
        """;

    /// <summary>v2: adds an <c>/owners</c> path and an <c>Owner</c> schema.</summary>
    public const string PetsAndOwners = """
        openapi: 3.0.0
        info:
          title: Petstore
          version: "2.0.0"
        servers:
          - url: https://petstore.example.com/api
        paths:
          /pets:
            get:
              operationId: listPets
              responses:
                "200":
                  description: ok
                  content:
                    application/json:
                      schema:
                        type: array
                        items:
                          $ref: "#/components/schemas/Pet"
          /owners:
            get:
              operationId: listOwners
              responses:
                "200":
                  description: ok
                  content:
                    application/json:
                      schema:
                        type: array
                        items:
                          $ref: "#/components/schemas/Owner"
        components:
          schemas:
            Pet:
              type: object
              properties:
                id: { type: integer, format: int64 }
                name: { type: string }
            Owner:
              type: object
              properties:
                id: { type: integer, format: int64 }
                fullName: { type: string }
        """;
}
