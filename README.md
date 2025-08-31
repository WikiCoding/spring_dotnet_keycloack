# Setup Keycloack
1. Navigate to http://localhost:8080 and login with keycloack credentials, for this demo it's `admin` and `admin`
2. Click on the top left dropdown menu which says `Keycloack` then click on `Create realm` and introduce a `Realm name`
3. Then go to `Clients` andadd in a `Client ID` leaving the `Client type` as `OpenID Connect` and click next
4. At `Capability config` we can keep all the settings, that being, `Client authentication=OFF`, `Authorization=OFF` and for `Authentication flow=Standard flow, Direct access grants` and click next
5. At `Login settings` all info is optional. `Web origins` can be sat to `*` as it allows CORS from all destinations
6. Then go to `Realm roles` and create the roles you want to have.
7. Then go to `Users` and then `Add user`.
8. Then set the password for that user by click on the `Username` -> `Credentials` -> `Add` and make sure that the password is sat to `Temporary=OFF`
9. After the user is create you can assign roles to that user. Click on the `Username` -> `Role mapping` -> `Assign role` -> `Filter by realm roles` and assign one of your roles.
10. Then, if you didn't set any validation rules for your users, navigate to `Configure -> Authentication -> Required actions` and disable all actions.

# Springboot application config
1. Dependencies
```xml
<dependency>
    <groupId>org.springframework.boot</groupId>
    <artifactId>spring-boot-starter-oauth2-client</artifactId>
</dependency>
<dependency>
    <groupId>org.springframework.boot</groupId>
    <artifactId>spring-boot-starter-oauth2-resource-server</artifactId>
</dependency>
<dependency>
    <groupId>org.springframework.boot</groupId>
    <artifactId>spring-boot-starter-security</artifactId>
</dependency>

<dependency>
    <groupId>org.springframework.security</groupId>
    <artifactId>spring-security-test</artifactId>
    <scope>test</scope>
</dependency>
```

2. configuration in `application.yml`
```yaml
server:
  port: 8081

spring:
  application:
    name: spring_keycloack_auth
  security:
    oauth2:
      client:
        registration:
          keycloak:
            client-id: my-java-app
            client-secret: WSULvSuw7QnPZWxqdOTbqWAYhtmPNR8n
            scope: openid,profile,email
        provider:
          keycloak:
            issuer-uri: http://localhost:8080/realms/myrealm
      resourceserver:
        jwt:
          issuer-uri: http://localhost:8080/realms/myrealm
```

2. config of `KeycloakRealmRoleConverter.java` so it can map the Keycloack Roles to something that spring security filter can understand
```java
import org.springframework.core.convert.converter.Converter;
import org.springframework.security.core.GrantedAuthority;
import org.springframework.security.core.authority.SimpleGrantedAuthority;
import org.springframework.security.oauth2.jwt.Jwt;

import java.util.Collection;
import java.util.List;
import java.util.stream.Collectors;

public class KeycloakRealmRoleConverter implements Converter<Jwt, Collection<GrantedAuthority>> {

    @Override
    public Collection<GrantedAuthority> convert(Jwt jwt) {
        Object realmAccess = jwt.getClaim("realm_access");
        if (realmAccess instanceof java.util.Map<?, ?> map && map.containsKey("roles")) {
            @SuppressWarnings("unchecked")
            List<String> roles = (List<String>) map.get("roles");
            return roles.stream()
                    .map(role -> role.startsWith("ROLE_") ? new SimpleGrantedAuthority(role)
                            : new SimpleGrantedAuthority("ROLE_" + role))
                    .collect(Collectors.toList());
        }
        return List.of();
    }
}
```

3. config of `springSecurity`
```java
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;
import org.springframework.security.config.annotation.web.builders.HttpSecurity;
import org.springframework.security.oauth2.server.resource.authentication.JwtAuthenticationConverter;
import org.springframework.security.web.SecurityFilterChain;

@Configuration
public class SecurityConfig {

    @Bean
    public SecurityFilterChain securityFilterChain(HttpSecurity http) throws Exception {
        http
                .authorizeHttpRequests(auth -> auth
                        .requestMatchers("/user/**").hasRole("USER")
                        .requestMatchers("/admin/**").hasRole("ADMIN")
                        .anyRequest().authenticated()
                )
                .oauth2ResourceServer(oauth2 -> oauth2
                        .jwt(jwt -> jwt.jwtAuthenticationConverter(jwtAuthenticationConverter()))
                )
                .oauth2Login(oauth2 -> {});

        return http.build();
    }

    private JwtAuthenticationConverter jwtAuthenticationConverter() {
        JwtAuthenticationConverter converter = new JwtAuthenticationConverter();
        converter.setJwtGrantedAuthoritiesConverter(new KeycloakRealmRoleConverter());
        return converter;
    }
}
```

4. Then the controllers look like
```java
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RestController;
import org.springframework.security.access.prepost.PreAuthorize;

@RestController
public class DemoController {

    @GetMapping("/user/hello")
    public String userHello() {
        return "Hello USER!";
    }

    @GetMapping("/admin/hello")
    public String adminHello() {
        return "Hello ADMIN!";
    }

    @GetMapping("/public")
    public String publicEndpoint() {
        return "Hello World (no auth needed)";
    }
}
```

# Dotnet application config
1. Dependencies
```xml
<PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="9.0.8" />
<PackageReference Include="System.IdentityModel.Tokens.Jwt" Version="8.14.0" />
```

2. Configuration in `appsettings.json`
```json
"Keycloack": {
  "MetadataAddress": "http://localhost:8080/realms/myrealm/.well-known/openid-configuration",
  "ValidIssuer": "http://localhost:8080/realms/myrealm",
  "Audience": "test"
}
```

3. configuration in `Program.cs`
```csharp
builder.Services.AddAuthorization();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.RequireHttpsMetadata = false;
        o.Audience = builder.Configuration["Keycloack:Audience"];
        o.MetadataAddress = builder.Configuration["Keycloack:MetadataAddress"];
        o.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
        {
            ValidIssuer = builder.Configuration["Keycloack:ValidIssuer"],
            ValidateIssuerSigningKey = true,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuer = true
        };
    });
```

4. here we also need to add a converter so `RoleClaimsTransformation.cs`
```csharp
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;
using System.Text.Json;

namespace dotnet_keycloack;

public class RoleClaimsTransformation : IClaimsTransformation
{
    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        var identity = principal.Identity as ClaimsIdentity;
        // when decoding the token with jwt.io roles is present under realm_access
        var realmAccessClaim = identity?.FindFirst("realm_access");
        if (realmAccessClaim != null)
        {
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true }; // Ignore case when deserializing JSON

            // Deserialize the realm_access JSON to extract the roles
            var realmAccess = JsonSerializer.Deserialize<RealmAccess>(realmAccessClaim.Value, options);

            if (realmAccess?.Roles != null)
            {
                foreach (var role in realmAccess.Roles)
                {
                    // Add each role as a Claim of type ClaimTypes.Role
                    identity.AddClaim(new Claim(ClaimTypes.Role, role));
                }
            }
        }

        return Task.FromResult(principal);
    }
    public class RealmAccess { public List<string>? Roles { get; set; } } // one user can be assigned multiple roles
}
```

5. Then on the controllers as example `KeycloackController.cs`
```csharp
[Route("/")]
[ApiController]
public class KeycloakController : ControllerBase
{
    [HttpGet("public")]
    public IActionResult GetSecureData()
    {
        return Ok("This is a secure endpoint!");
    }

    [HttpGet("admin/hello")]
    [Authorize(Roles = "ADMIN")]
    public IActionResult GetAdminData()
    {
        return Ok("This is an admin-only endpoint!");
    }

    [HttpGet("user/hello")]
    [Authorize(Roles = "user")]
    public IActionResult GetUserData()
    {
        return Ok("This is a user-only endpoint!");
    }
}
```

# docker-compose.yaml
```yaml
services:
  keycloak:
    image: quay.io/keycloak/keycloak:25.0.6
    container_name: keycloak
    command: start-dev
    environment:
      KEYCLOAK_ADMIN: admin
      KEYCLOAK_ADMIN_PASSWORD: admin
    ports:
      - "8080:8080"
    restart: unless-stopped
```

# getting the access token
POST request to http://localhost:8080/realms/myrealm/protocol/openid-connect/token - where `myrealm` is the realm name you previously created - and body with `Content-Type: x-www-form-urlencoded` with the following body:
```
cliend_id=<your-client-id>
client_secret=<get-this-secret-from-your-client-credentials>
username=<username-you-want-to-auth>
password=<password-for-that-username>
grant_type=password
```