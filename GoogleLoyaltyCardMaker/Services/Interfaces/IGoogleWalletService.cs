using System.Threading;
using System.Threading.Tasks;
using Google.Apis.Walletobjects.v1.Data;
using Uri = System.Uri;

namespace GoogleLoyaltyCardMaker.Services.Interfaces
{
    public interface IGoogleWalletService
    {
        /// <summary>
        /// Authenticates the Google Wallet Service with the provided private key.
        /// </summary>
        /// <param name="privateKeyPath">Absolute path to the private key json file.</param>
        void Authenticate(string privateKeyPath);
        
        /// <summary>
        /// Creates a Google Wallet Class which can be used as a template to create objects.
        /// </summary>
        /// <param name="issuerId">Issuer ID provided by Google</param>
        /// <param name="classSuffix">Proposed name of class. Must be unique.</param>
        /// <param name="loyaltyClass"><see cref="LoyaltyClass"/> to create.</param>
        /// <param name="cancellationToken"><see cref="CancellationToken"/></param>
        Task CreateClass(
            string issuerId,
            string classSuffix,
            LoyaltyClass loyaltyClass,
            CancellationToken cancellationToken = default);
    
        /// <summary>
        /// Creates a Google Wallet Object from an existing wallet class.
        /// </summary>
        /// <param name="issuerId">Issuer ID provided by Google</param>
        /// <param name="classSuffix">Name of existing class</param>
        /// <param name="objectSuffix">Unique object name for the pass to create</param>
        /// <param name="loyaltyObject"><see cref="LoyaltyObject"/> to create</param>
        /// <param name="cancellationToken"><see cref="CancellationToken"/></param>
        /// <returns></returns>
        Task CreateObject(
            string issuerId,
            string classSuffix,
            string objectSuffix,
            LoyaltyObject loyaltyObject,
            CancellationToken cancellationToken = default);
    
        /// <summary>
        /// Creates a link to the Google Wallet Object so a customer can add the pass to their wallet.
        /// </summary>
        /// <param name="issuerId">Issuer ID provided by Google</param>
        /// <param name="classSuffix">Name of existing class</param>
        /// <param name="objectSuffix">Name of existing object</param>
        /// <returns>Link to the pass.</returns>
        Task<Uri> CreateLinkForObject(string issuerId, string classSuffix, string objectSuffix);
    
        /// <summary>
        /// Updates a class with the given suffix with the provided <see cref="LoyaltyClass"/>.
        /// </summary>
        /// <param name="issuerId">ID of the issuer provided by Google</param>
        /// <param name="classSuffix">The unique name of the class to update</param>
        /// <param name="loyaltyClass"><see cref="LoyaltyClass"/> to update the class to</param>
        /// <param name="cancellationToken"></param>
        Task UpdateClass(string issuerId, string classSuffix, LoyaltyClass loyaltyClass,
            CancellationToken cancellationToken = default);
    
        /// <summary>
        /// Updates an object with the given suffix with the provided <see cref="LoyaltyObject"/>.
        /// </summary>
        /// <param name="issuerId">ID of the issuer provided by Google</param>
        /// <param name="objectSuffix">The unique name of the object to update</param>
        /// <param name="loyaltyObject"><see cref="LoyaltyObject"/> to update the object to</param>
        /// <param name="cancellationToken"></param>
        Task UpdateObject(string issuerId, string objectSuffix, LoyaltyObject loyaltyObject,
            CancellationToken cancellationToken = default);
    
        /// <summary>
        /// Expires an object with the given suffix.
        /// </summary>
        /// <param name="issuerId">ID of the issuer provided by Google</param>
        /// <param name="objectSuffix">The unique name of the object to expire</param>
        /// <param name="cancellationToken"></param>
        Task ExpireObject(string issuerId, string objectSuffix, CancellationToken cancellationToken = default);
        
        /// <summary>
        /// Gets an existing loyalty class or object from Google wallet.
        /// </summary>
        /// <param name="issuerId">Issuer ID provided by google.</param>
        /// <param name="id">Class or object ID</param>
        /// <param name="cancellationToken"></param>
        /// <typeparam name="T">Should be <see cref="LoyaltyClass"/> or <see cref="LoyaltyObject"/></typeparam>
        /// <returns>The <see cref="T"/> associated with the id Given</returns>
        Task<T?> GetLoyaltyItem<T>(
            string issuerId,
            string id,
            CancellationToken cancellationToken = default) where T : class;
    }
}