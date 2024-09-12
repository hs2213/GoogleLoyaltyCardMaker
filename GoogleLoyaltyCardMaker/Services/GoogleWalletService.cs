using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.IO;
using System.Security.Authentication;
using System.Threading;
using System.Threading.Tasks;
using global::System;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Google.Apis.Walletobjects.v1;
using Google.Apis.Walletobjects.v1.Data;
using GoogleLoyaltyCardMaker.Services.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Uri = System.Uri;

namespace GoogleLoyaltyCardMaker.Services
{
    public class GoogleWalletService : IGoogleWalletService
    {
        private readonly ILogger<GoogleWalletService> _logger;

        private bool _authenticated = false;
    
        /// <summary>
        /// Service account credentials for Google Wallet APIs
        /// </summary>
        private static ServiceAccountCredential _credentials = default!;

        /// <summary>
        /// Google Wallet service client
        /// </summary>
        private static WalletobjectsService _service = default!;
    
        public GoogleWalletService(
            ILogger<GoogleWalletService> logger)
        {
            _logger = logger;
        }
    
        public void Authenticate(string privateKeyPath)
        {
            if (string.IsNullOrWhiteSpace(privateKeyPath))
            {
                throw new ArgumentException("Key Path cannot be null or empty", nameof(privateKeyPath));
            }
            
            ServiceAccountCredential? credentials = (ServiceAccountCredential)GoogleCredential
                .FromFile(privateKeyPath)
                .CreateScoped(new List<string>
                {
                    WalletobjectsService.ScopeConstants.WalletObjectIssuer
                })
                .UnderlyingCredential;

            if (credentials == null)
            {
                _logger.LogWarning("Failed to authenticate, ensure the key file is correct.");
                return;
            }

            _credentials = credentials;
        
            _service = new WalletobjectsService(
                new BaseClientService.Initializer()
                {
                    HttpClientInitializer = _credentials
                });
        
            _authenticated = true;
        }

        private void CheckAuthentication()
        {
            if (_authenticated)
            {
                return;
            }
        
            throw new AuthenticationException("Cannot Complete Operation: Not Authenticated");
        }

        /// <summary>
        /// Checks if a class with the specified ID exists already for the issuer.
        /// </summary>
        /// <param name="classId">Combination of IssuerId.ClassSuffix</param>
        /// <param name="cancellationToken"></param>
        /// <returns>True if the class already exists</returns>
        public async Task<bool> DoesClassExist(string classId, CancellationToken cancellationToken = default)
        {
            JObject? jsonResponse = await GetClassJson(classId, cancellationToken);
        
            return Is404Returned(jsonResponse, classId) == false;
        }

        private bool Is404Returned(JObject? jsonResponse, string id)
        {
            if (jsonResponse == null)
            {
                _logger.LogWarning("Failed to check if class exists: {ClassId} as retrieval failed", id);
                return true;
            }
        
            return jsonResponse["error"]?.Value<int>("code") == 404;
        } 

        /// <summary>
        /// Gets the JSON of an existing class from its class ID.
        /// </summary>
        /// <param name="classId">{IssuerId}.{ClassSuffix}</param>
        /// <param name="cancellationToken"></param>
        /// <returns>The json of the existing class or null if an error occurs</returns>
        private async Task<JObject?> GetClassJson(string classId, CancellationToken cancellationToken = default)
        {
            Stream responseStream = await _service.Loyaltyclass
                .Get(classId)
                .ExecuteAsStreamAsync(cancellationToken);

            return await ExtractJsonFromResponse(classId, responseStream);
        }

        private async Task<JObject?> GetObjectJson(string objectId, CancellationToken cancellationToken = default)
        {
            Stream responseStream = await _service.Loyaltyobject
                .Get(objectId)
                .ExecuteAsStreamAsync(cancellationToken);

            return await ExtractJsonFromResponse(objectId, responseStream);
        }

        private async Task<JObject?> ExtractJsonFromResponse(
            string id,
            Stream responseStream)
        {
            using StreamReader responseReader = new StreamReader(responseStream);
        
            var jsonResponse = JObject.Parse(await responseReader.ReadToEndAsync());

            return jsonResponse;
        }

        public async Task<T?> GetLoyaltyItem<T>(
            string issuerId,
            string id,
            CancellationToken cancellationToken = default) where T: class
        {        
            CheckAuthentication();

            id = $"{issuerId}.{id}";
        
            JObject? jsonResponse = null;

            if (typeof(T) != typeof(LoyaltyClass) && typeof(T) != typeof(LoyaltyObject))
            {
                throw new ArgumentException($"Can only get loyalty class or object not {typeof(T).Name} given", nameof(T));
            }
        
            if (typeof(T) == typeof(LoyaltyClass))
            {
                jsonResponse = await GetClassJson(id, cancellationToken);
            }
            else
            {
                jsonResponse = await GetObjectJson(id, cancellationToken);
            }

            if (jsonResponse == null)
            {
                return null;
            }
        
            return Is404Returned(jsonResponse, id) ? null : jsonResponse.ToObject<T>();
        }
    
        /// <summary>
        /// Creates a Google Wallet Class which can be used as a template to create objects.
        /// </summary>
        /// <param name="issuerId">Issuer ID provided by Google</param>
        /// <param name="classSuffix">Proposed name of class. Must be unique.</param>
        /// <param name="loyaltyClass"><see cref="LoyaltyClass"/> to create.</param>
        /// <param name="cancellationToken"><see cref="CancellationToken"/></param>
        public async Task CreateClass(
            string issuerId,
            string classSuffix,
            LoyaltyClass loyaltyClass,
            CancellationToken cancellationToken = default)
        {
            CheckAuthentication();
        
            string classId = $"{issuerId}.{classSuffix}";

            if (await DoesClassExist(classId, cancellationToken))
            {
                throw new ArgumentException($"Could not create class as class already exists: {classSuffix}", nameof(classSuffix));
            }
        
            await _service.Loyaltyclass
                .Insert(loyaltyClass)
                .ExecuteAsync(cancellationToken);
        
            _logger.LogInformation("Created Class: {ClassId}", classId);
        }

        public async Task CreateObject(
            string issuerId,
            string classSuffix,
            string objectSuffix,
            LoyaltyObject loyaltyObject,
            CancellationToken cancellationToken = default)
        {
            CheckAuthentication();
        
            string classId = $"{issuerId}.{classSuffix}";

            if (await DoesClassExist(classId, cancellationToken) == false)
            {
                throw new ArgumentException($"Could not create class as class does not exist: {classSuffix}",
                    nameof(classSuffix));
            }

            string objectId = $"{issuerId}.{objectSuffix}";

            await _service.Loyaltyobject.Insert(loyaltyObject)
                .ExecuteAsync(cancellationToken);

            _logger.LogInformation("Created Object: {ClassId}", objectId);
        }

        public async Task UpdateClass(string issuerId, string classSuffix, LoyaltyClass loyaltyClass, CancellationToken cancellationToken = default)
        {
            CheckAuthentication();
        
            string classId = $"{issuerId}.{classSuffix}";
        
            if (await DoesClassExist(classId, cancellationToken) == false)
            {
                throw new ArgumentException($"Could not update class as class does not exist: {issuerId}.{classSuffix}", nameof(classSuffix));
            }

            loyaltyClass.ReviewStatus = "UNDER_REVIEW";
        
            await _service.Loyaltyclass.Update(loyaltyClass, classId).ExecuteAsync(cancellationToken);
        }
    
        public async Task UpdateObject(string issuerId, string objectSuffix, LoyaltyObject loyaltyObject, CancellationToken cancellationToken = default)
        {
            CheckAuthentication();
        
            string objectId = $"{issuerId}.{objectSuffix}";

            LoyaltyObject? retrievedObject = await GetLoyaltyItem<LoyaltyObject>(issuerId, objectSuffix, cancellationToken);
        
            if (retrievedObject == null)
            {
                throw new ArgumentException($"Could not update object as object does not exist: {issuerId}.{objectSuffix}", nameof(objectSuffix));
            }
        
            await _service.Loyaltyobject.Update(loyaltyObject, objectId).ExecuteAsync(cancellationToken);
        }
    
        public async Task ExpireObject(string issuerId, string objectSuffix, CancellationToken cancellationToken = default)
        {
            CheckAuthentication();
        
            string objectId = $"{issuerId}.{objectSuffix}";

            LoyaltyObject? retrievedObject = await GetLoyaltyItem<LoyaltyObject>(issuerId, objectSuffix, cancellationToken);
        
            if (retrievedObject == null)
            {
                throw new ArgumentException($"Could not expire object as object does not exist: {issuerId}.{objectSuffix}", nameof(objectSuffix));
            }
        
            // Patch the object, setting the pass as expired
            LoyaltyObject patchBody = new LoyaltyObject
            {
                State = "EXPIRED"
            };

            await _service.Loyaltyobject
                .Patch(patchBody, objectId)
                .ExecuteAsync(cancellationToken);
        }
    
        public async Task<Uri> CreateLinkForObject(string issuerId, string classSuffix, string objectSuffix)
        {
            CheckAuthentication();
        
            JsonSerializerSettings excludeNulls = new JsonSerializerSettings()
            {
                NullValueHandling = NullValueHandling.Ignore
            };
        
            JObject serializedClass = JObject.Parse(
                JsonConvert.SerializeObject(await GetLoyaltyItem<LoyaltyClass>(issuerId, classSuffix),
                    excludeNulls));
            JObject serializedObject = JObject.Parse(
                JsonConvert.SerializeObject(await GetLoyaltyItem<LoyaltyObject>(issuerId, objectSuffix),
                    excludeNulls));

            // Create the JWT as a JSON object
            JObject jwtPayload = JObject.Parse(JsonConvert.SerializeObject(new
            {
                iss = _credentials.Id,
                aud = "google",
                origins = new List<string>
                {
                    "https://wwww.salontracker.com"
                },
                typ = "savetowallet",
                payload = JObject.Parse(JsonConvert.SerializeObject(new
                {
                    // The listed classes and objects will be created
                    // when the user saves the pass to their wallet
                    loyaltyClasses = new List<JObject>
                    {
                        serializedClass
                    },
                    loyaltyObjects = new List<JObject>
                    {
                        serializedObject
                    }
                }))
            }));

            // Deserialize into a JwtPayload
            JwtPayload claims = JwtPayload.Deserialize(jwtPayload.ToString());

            // The service account credentials are used to sign the JWT
            RsaSecurityKey key = new RsaSecurityKey(_credentials.Key);
            SigningCredentials signingCredentials = new SigningCredentials(
                key, SecurityAlgorithms.RsaSha256);
            JwtSecurityToken jwt = new JwtSecurityToken(
                new JwtHeader(signingCredentials), claims);
            string token = new JwtSecurityTokenHandler().WriteToken(jwt);

            return new Uri($"https://pay.google.com/gp/v/save/{token}");
        }
    }
}