using Microsoft.Kiota.Abstractions.Serialization;

namespace VaultDataApi.Client;

/// <summary>
/// 	Reads the typed resources in the <c>included</c> maps of a collection response.
/// </summary>
/// <remarks>
/// 	A collection response can include its folders and property definitions in maps that use the resource ID as the key
/// 	(ex. <c>included.folder</c>).
/// 	The spec gives each map as <c>additionalProperties: $ref Folder</c>, which is correct.
/// 	Kiota does not generate dictionaries from <c>additionalProperties</c>, so it puts each entry in
/// 	<see cref="IAdditionalDataHolder.AdditionalData"/> as an <see cref="UntypedNode"/>.
/// 	These methods change those entries into the generated models.
/// </remarks>
public static class IncludedResourceExtensions
{
	/// <summary>
	/// 	Gets the entries of an <c>included</c> map as generated models, by resource ID.
	/// </summary>
	/// <typeparam name="T">
	/// 	The generated model of the map entries (ex. <see cref="Models.Folder"/>).
	/// </typeparam>
	/// <param name="includedMap">
	/// 	The map (ex. <c>FileVersionResults.Included.Folder</c>).
	/// </param>
	/// <param name="factory">
	/// 	The factory of the model (ex. <c>Folder.CreateFromDiscriminatorValue</c>).
	/// </param>
	/// <param name="cancellationToken">
	/// 	The token to cancel the operation.
	/// </param>
	/// <returns>
	/// 	The models by resource ID. Empty if <paramref name="includedMap"/> is <see langword="null"/>.
	/// </returns>
	public static async Task<IReadOnlyDictionary<string, T>> GetIncludedAsync<T>(
		this IAdditionalDataHolder? includedMap,
		ParsableFactory<T> factory,
		CancellationToken cancellationToken = default)
		where T : IParsable
	{
		Dictionary<string, T> resources = [];

		foreach (KeyValuePair<string, object> entry in includedMap?.AdditionalData ?? new Dictionary<string, object>())
		{
			if (entry.Value is not UntypedObject untypedResource)
			{
				continue;
			}

			// Write the untyped JSON again, then read it with the factory of the generated model.
			string json = await KiotaJsonSerializer.SerializeAsStringAsync(untypedResource, serializeOnlyChangedValues: false, cancellationToken);
			T? resource = await KiotaJsonSerializer.DeserializeAsync(json, factory, cancellationToken);

			if (resource is not null)
			{
				resources[entry.Key] = resource;
			}
		}

		return resources;
	}
}
