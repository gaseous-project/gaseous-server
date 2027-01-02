using System;
using System.Data;
using System.Threading.Tasks;
using gaseous_server.Classes.Metadata;
using gaseous_server.Models;
using System.Linq;
using HasheousClient.Models;
using gaseous_server.Classes.Plugins.MetadataProviders.MetadataTypes;
using NuGet.Protocol.Plugins;
using static gaseous_server.Classes.FileSignature;

namespace gaseous_server.Classes
{
	public class MetadataManagement : QueueItemStatus
	{
		public MetadataManagement()
		{

		}

		public MetadataManagement(object callingQueueItem)
		{
			this.CallingQueueItem = callingQueueItem;
		}

		private static bool Processing = false;

		public static FileSignature.MetadataSources[] BlockedMetadataSource = new FileSignature.MetadataSources[]
		{
			FileSignature.MetadataSources.RetroAchievements
		};

		public enum MetadataMapSupportDataTypes
		{
			UserManualLink
		}

		// static memory cache for database queries (snapshot cloning enabled so retrieved objects can be safely mutated)
		private static MemoryCache DatabaseMemoryCache = new MemoryCache(
			maxSize: 500,
			cloneOnSet: true,
			cloneOnGet: true,
			cloner: CloneForCache
		);

		private static long? ReadMetadataSourceId(object value)
		{
			if (value == DBNull.Value)
			{
				return null;
			}

			long sourceId = (long)value;
			return sourceId == -1 ? null : sourceId;
		}

		/// <summary>
		/// Custom clone delegate used by the in-memory cache to snapshot supported object types.
		/// Ensures internal collections are copied so callers cannot mutate the cached instance.
		/// </summary>
		private static object CloneForCache(object source)
		{
			try
			{
				if (source is MetadataMap mm)
				{
					return new MetadataMap
					{
						Id = mm.Id,
						PlatformId = mm.PlatformId,
						SignatureGameName = mm.SignatureGameName,
						MetadataMapItems = mm.MetadataMapItems?.Select(i => new MetadataMap.MetadataMapItem
						{
							SourceType = i.SourceType,
							SourceId = i.SourceId,
							AutomaticMetadataSourceId = i.AutomaticMetadataSourceId,
							Preferred = i.Preferred,
							IsManual = i.IsManual
						}).ToList()
					};
				}
				else if (source is List<long> longList)
				{
					return new List<long>(longList); // shallow copy list of value types
				}
				// Return original for unsupported types (they'll either be immutable or not mutated downstream)
				return source;
			}
			catch
			{
				// Fail open: if cloning fails, return original reference (better than throwing inside cache path)
				return source;
			}
		}

		/// <summary>
		/// Creates a new metadata map, if one with the same platformId and name does not already exist.
		/// </summary>
		/// <param name="platformId">
		/// The ID of the platform to which the metadata map belongs.
		/// </param>
		/// <param name="name">
		/// The name of the metadata map.
		/// </param>
		/// <returns>
		/// The ID of the new metadata map, or the ID of the existing metadata map if one already exists.
		/// </returns>
		public static MetadataMap? NewMetadataMap(long platformId, string name)
		{
			if (Processing == true)
			{
				// loop until processing = false
				while (Processing == true)
				{
					System.Threading.Thread.Sleep(500);
				}
			}
			Processing = true;

			// strip version number from name
			name = Common.StripVersionsFromFileName(name);
			// create the "name with 'The' moved to the end" version of the name for signature matching purposes (e.g., "The Legend of Zelda" becomes "Legend of Zelda, The")
			string nameThe = "";
			if (name.StartsWith("The ", StringComparison.InvariantCultureIgnoreCase))
			{
				nameThe = name.Substring(4) + ", The";
			}
			else
			{
				nameThe = name;
			}

			// store the metadata map
			Database db = new Database(Database.databaseType.MySql, Config.DatabaseConfiguration.ConnectionString);
			string sql = "";
			Dictionary<string, object> dbDict = new Dictionary<string, object>()
			{
				{ "@platformId", platformId },
				{ "@name", name },
				{ "@nameThe", nameThe }
			};
			DataTable dt = new DataTable();

			// check if the metadata map already exists
			MetadataMap? existingMetadataMap = GetMetadataMap(platformId, name).Result;
			if (existingMetadataMap != null)
			{
				Processing = false;
				return existingMetadataMap;
			}

			// create the metadata map
			sql = "INSERT INTO MetadataMap (PlatformId, SignatureGameName, SignatureGameNameThe) VALUES (@platformId, @name, @nameThe); SELECT CAST(LAST_INSERT_ID() AS SIGNED);";
			dt = db.ExecuteCMD(sql, dbDict);

			long metadataMapId = (long)dt.Rows[0][0];

			// create dummy game metadata item and capture id
			sql = "INSERT INTO Metadata_Game (SourceId, Name, NameThe, dateAdded, lastUpdated) VALUES (@sourceid, @name, @nameThe, @dateadded, @lastupdated); SELECT CAST(LAST_INSERT_ID() AS SIGNED);";
			dbDict = new Dictionary<string, object>()
			{
				{ "@sourceid", FileSignature.MetadataSources.None },
				{ "@name", name },
				{ "@nameThe", nameThe },
				{ "@dateadded", DateTime.UtcNow },
				{ "@lastupdated", DateTime.UtcNow }
			};
			dt = db.ExecuteCMD(sql, dbDict);

			long gameId = (long)dt.Rows[0][0];

			// add default metadata sources
			AddMetadataMapItem(metadataMapId, FileSignature.MetadataSources.None, gameId, true, false, gameId);

			// return the new metadata map
			MetadataMap? RetVal = GetMetadataMap(metadataMapId).Result;
			Processing = false;
			return RetVal;
		}

		/// <summary>
		/// Adds a metadata map item to the database.
		/// </summary>
		/// <param name="metadataMapId">
		/// The ID of the metadata map to which the item belongs.
		/// </param>
		/// <param name="sourceType">
		/// The type of the metadata source.
		/// </param>
		/// <param name="sourceId">
		/// The ID of the metadata source.
		/// </param>
		/// <param name="preferred">
		/// Whether the metadata source is preferred.
		/// </param>
		/// <param name="IsManual">
		/// Whether this metadata source was maunally configured by the user. Prevents automatic updates. Can be modified by the user.
		/// </param>
		/// <param name="AutomaticMetadataSourceId">
		/// The unique identifier for the data source as provided by the automatic metadata fetcher.
		/// </param>
		/// <remarks>
		/// If the metadata source is preferred, all other metadata sources for the same metadata map will be set to not preferred.
		/// </remarks>
		public static void AddMetadataMapItem(long metadataMapId, FileSignature.MetadataSources sourceType, long sourceId, bool preferred, bool IsManual, long AutomaticMetadataSourceId)
		{
			Database db = new Database(Database.databaseType.MySql, Config.DatabaseConfiguration.ConnectionString);
			string sql = "";
			Dictionary<string, object> dbDict = new Dictionary<string, object>()
			{
				{ "@metadataMapId", metadataMapId },
				{ "@sourceType", sourceType },
				{ "@sourceId", sourceId },
				{ "@preferred", preferred },
				{ "@processedatimport", false },
				{ "@isManual", IsManual },
				{ "@automaticMetadataSourceId", AutomaticMetadataSourceId }
			};

			if (preferred == true)
			{
				// set all other items to not preferred
				sql = "UPDATE MetadataMapBridge SET Preferred = 0 WHERE ParentMapId = @metadataMapId;";
				db.ExecuteCMD(sql, dbDict);
			}

			// Use INSERT ... ON DUPLICATE KEY UPDATE so that a preferred flag change is reflected even if the row exists
			sql = "INSERT INTO MetadataMapBridge (ParentMapId, MetadataSourceType, MetadataSourceId, Preferred, ProcessedAtImport, IsManual, AutomaticMetadataSourceId) VALUES (@metadataMapId, @sourceType, @sourceId, @preferred, @processedatimport, @isManual, @automaticMetadataSourceId) ON DUPLICATE KEY UPDATE Preferred = VALUES(Preferred), IsManual = VALUES(IsManual), AutomaticMetadataSourceId = VALUES(AutomaticMetadataSourceId);";
			db.ExecuteCMD(sql, dbDict);
			db.ExecuteCMD("DELETE FROM MetadataMapAgeGroup WHERE MetadataMapId = @metadataMapId;", dbDict);

			// invalidate cache so subsequent GetMetadataMap sees the new/updated item
			DatabaseMemoryCache.RemoveCacheObject("MetadataMap_" + metadataMapId.ToString());
			RefreshNotificationSignal.MarkMetadataChanged();
		}

		/// <summary>
		/// Updates a metadata map item in the database.
		/// </summary>
		/// <param name="metadataMapId">
		/// The ID of the metadata map to which the item belongs.
		/// </param>
		/// <param name="SourceType">
		/// The type of the metadata source.
		/// </param>
		/// <param name="sourceId">
		/// The ID of the metadata source.
		/// </param>
		/// <param name="preferred">
		/// Whether the metadata source is preferred.
		/// </param>
		/// <param name="IsManual">
		/// Whether this metadata source was maunally configured by the user. Prevents automatic updates. Can be modified by the user.
		/// </param>
		/// <param name="AutomaticMetadataSourceId">
		/// The unique identifier for the data source as provided by the automatic metadata fetcher.
		/// </param>
		/// /// <remarks>
		/// If the metadata source is preferred, all other metadata sources for the same metadata map will be set to not preferred.
		/// </remarks>
		public static void UpdateMetadataMapItem(long metadataMapId, FileSignature.MetadataSources SourceType, long? sourceId = null, bool? preferred = null, bool? IsManual = null, long? AutomaticMetadataSourceId = null)
		{
			Database db = new Database(Database.databaseType.MySql, Config.DatabaseConfiguration.ConnectionString);
			string sql = "";
			Dictionary<string, object> dbDict = new Dictionary<string, object>()
			{
				{ "@metadataMapId", metadataMapId },
				{ "@sourceType", SourceType },
				{ "@sourceId", sourceId ?? (object)DBNull.Value },
				{ "@preferred", preferred ?? (object)DBNull.Value },
				{ "@isManual", IsManual ?? (object)DBNull.Value },
				{ "@automaticMetadataSourceId", AutomaticMetadataSourceId ?? (object)DBNull.Value }
			};

			List<string> setClauses = new List<string>();
			List<string> whereClauses = new List<string>();
			if (sourceId != null)
			{
				setClauses.Add("MetadataSourceId = @sourceId");
				whereClauses.Add("NULLIF(MetadataSourceId, -1) = @sourceId");
			}
			if (IsManual != null)
			{
				setClauses.Add("IsManual = @isManual");
				whereClauses.Add("IsManual = @isManual");
			}
			if (AutomaticMetadataSourceId != null)
			{
				setClauses.Add("AutomaticMetadataSourceId = @automaticMetadataSourceId");
				whereClauses.Add("AutomaticMetadataSourceId = @automaticMetadataSourceId");
			}

			string setClause = string.Join(", ", setClauses);
			string whereClause = string.Join(" AND ", whereClauses);

			if (preferred == true)
			{
				// set all other items to not preferred, and update this one to preferred
				sql = "UPDATE MetadataMapBridge SET Preferred = 0 WHERE ParentMapId = @metadataMapId; UPDATE MetadataMapBridge SET Preferred = @preferred WHERE ParentMapId = @metadataMapId AND MetadataSourceType = @sourceType;";
				db.ExecuteCMD(sql, dbDict);
				// ensure cache invalidated even if no other fields are changing
				DatabaseMemoryCache.RemoveCacheObject("MetadataMap_" + metadataMapId.ToString());
				RefreshNotificationSignal.MarkMetadataChanged();
			}

			// only make changes to other fields if there is something to change
			if (whereClause == "")
			{
				return; // cache already cleared above if preferred was toggled
			}

			// update the metadata map item
			sql = $"UPDATE MetadataMapBridge SET {setClause} WHERE ParentMapId = @metadataMapId AND MetadataSourceType = @sourceType;";
			db.ExecuteCMD(sql, dbDict);
			if (sourceId != null)
			{
				db.ExecuteCMD("DELETE FROM MetadataMapAgeGroup WHERE MetadataMapId = @metadataMapId;", dbDict);
			}

			// clear the cache for this metadata map if present (covers non-preferred updates)
			DatabaseMemoryCache.RemoveCacheObject("MetadataMap_" + metadataMapId.ToString());
			RefreshNotificationSignal.MarkMetadataChanged();
		}

		public static void PurgeItemFromCache(long metadataMapId)
		{
			DatabaseMemoryCache.RemoveCacheObject("MetadataMap_" + metadataMapId.ToString());
		}

		/// <summary>
		/// Gets a metadata map from the database.
		/// </summary>
		/// <param name="platformId">
		/// The ID of the platform to which the metadata map belongs.
		/// </param>
		/// <param name="name">
		/// The name of the metadata map.
		/// </param>
		/// <returns>
		/// The metadata map, or null if it does not exist.
		/// </returns>
		/// <remarks>
		/// This method will return the first metadata map found with the given platformId and name.
		/// </remarks>
		private static async Task<MetadataMap?> GetMetadataMap(long platformId, string name)
		{
			// check the cache first
			long? cachedMetadataMap = (long?)DatabaseMemoryCache.GetCacheObject("MetadataMap_PlatformId_" + platformId.ToString() + "_Name_" + name.Trim());

			if (cachedMetadataMap != null)
			{
				return await GetMetadataMap((long)cachedMetadataMap);
			}

			Database db = new Database(Database.databaseType.MySql, Config.DatabaseConfiguration.ConnectionString);
			string sql = "";
			Dictionary<string, object> dbDict = new Dictionary<string, object>()
			{
				{ "@platformId", platformId },
				{ "@name", name.Trim() }
			};
			DataTable dt = new DataTable();

			sql = "SELECT Id FROM MetadataMap WHERE PlatformId = @platformId AND SignatureGameName = @name;";
			dt = await db.ExecuteCMDAsync(sql, dbDict);

			if (dt.Rows.Count > 0)
			{
				// add to cache
				DatabaseMemoryCache.SetCacheObject("MetadataMap_PlatformId_" + platformId.ToString() + "_Name_" + name.Trim(), (long)dt.Rows[0]["Id"], 3600);

				return await GetMetadataMap((long)dt.Rows[0]["Id"]);
			}

			return null;
		}

		/// <summary>
		/// Gets a metadata map from the database.
		/// </summary>
		/// <param name="metadataMapId">
		/// The ID of the metadata map.
		/// </param>
		/// <returns>
		/// The metadata map, or null if it does not exist.
		/// </returns>
		/// <remarks>
		/// This method will return the metadata map with the given ID.
		/// </remarks>
		public static async Task<MetadataMap?> GetMetadataMap(long metadataMapId)
		{
			// check the cache first
			MetadataMap? cachedMetadataMap = (MetadataMap?)DatabaseMemoryCache.GetCacheObject("MetadataMap_" + metadataMapId.ToString());
			if (cachedMetadataMap != null)
			{
				if (await ValidateMetadataMap(cachedMetadataMap) == false)
				{
					// if the cached metadata map is invalid, remove it from the cache and continue to fetch a valid one from the database
					DatabaseMemoryCache.RemoveCacheObject("MetadataMap_" + metadataMapId.ToString());
				}
				else
				{
					return cachedMetadataMap;
				}
			}

			Database db = new Database(Database.databaseType.MySql, Config.DatabaseConfiguration.ConnectionString);
			Dictionary<string, object> dbDict = new Dictionary<string, object>()
			{
				{ "@metadataMapId", metadataMapId }
			};

			string sql = "SELECT * FROM MetadataMap JOIN MetadataMapBridge ON MetadataMap.Id = MetadataMapBridge.ParentMapId WHERE Id = @metadataMapId;";
			DataTable dt = await db.ExecuteCMDAsync(sql, dbDict);

			if (dt.Rows.Count > 0)
			{
				MetadataMap metadataMap = new MetadataMap()
				{
					Id = (long)dt.Rows[0]["Id"],
					PlatformId = (long)dt.Rows[0]["PlatformId"],
					SignatureGameName = dt.Rows[0]["SignatureGameName"]?.ToString() ?? string.Empty,
					SignatureGameNameThe = dt.Rows[0]["SignatureGameNameThe"]?.ToString() ?? string.Empty,
					MetadataMapItems = new List<MetadataMap.MetadataMapItem>()
				};

				foreach (DataRow dr in dt.Rows)
				{
					MetadataMap.MetadataMapItem metadataMapItem = new MetadataMap.MetadataMapItem()
					{
						SourceType = (FileSignature.MetadataSources)dr["MetadataSourceType"],
						SourceId = ReadMetadataSourceId(dr["MetadataSourceId"]),
						Preferred = (bool)dr["Preferred"],
						AutomaticMetadataSourceId = dr["AutomaticMetadataSourceId"] == DBNull.Value ? null : (long?)dr["AutomaticMetadataSourceId"],
						IsManual = (bool)dr["IsManual"]
					};

					if (!BlockedMetadataSource.Contains(metadataMapItem.SourceType))
					{
						metadataMap.MetadataMapItems.Add(metadataMapItem);
					}
				}

				if (metadataMap.MetadataMapItems == null || metadataMap.MetadataMapItems.Count == 0)
				{
					throw new Exception("Metadata map has no metadata map items.");
				}

				// verify there is only one preferred item
				int preferredCount = metadataMap.MetadataMapItems.Count(x => x.Preferred);
				if (preferredCount < 1 || preferredCount > 1)
				{
					// something is broken here - lets fix it!
					// set and save the preferred item to the first non-null source id, or the none source if all source ids are null
					FileSignature.MetadataSources preferredSourceType = FileSignature.MetadataSources.None;
					foreach (var item in metadataMap.MetadataMapItems)
					{
						if (item.SourceType != FileSignature.MetadataSources.None)
						{
							if (item.SourceId != null)
							{
								preferredSourceType = item.SourceType;
								break;
							}
						}
					}
					UpdateMetadataMapItem(metadataMap.Id, preferredSourceType, null, true, null, null);
				}

				// add to cache
				DatabaseMemoryCache.SetCacheObject("MetadataMap_" + metadataMapId.ToString(), metadataMap, 3600);

				return metadataMap;
			}

			return null;
		}

		private static async Task<bool> ValidateMetadataMap(MetadataMap metadataMap)
		{
			// check that the metadata map has at least the none source type
			if (metadataMap.MetadataMapItems == null || metadataMap.MetadataMapItems.Count == 0 || !metadataMap.MetadataMapItems.Any(x => x.SourceType == FileSignature.MetadataSources.None))
			{
				return false;
			}

			// check that there is only one preferred item
			int preferredCount = metadataMap.MetadataMapItems.Count(x => x.Preferred);
			if (preferredCount < 1 || preferredCount > 1)
			{
				return false;
			}

			return true;
		}

		/// <summary>
		/// Sets supplemental metadata for a metadata map (e.g., user manual link) and clears the related cache so future reads get updated values.
		/// </summary>
		/// <param name="metadataMapId">The unique identifier of the metadata map to update.</param>
		/// <param name="dataType">The type of support data being stored (currently only UserManualLink).</param>
		/// <param name="data">The value to store for the specified support data type.</param>
		/// <remarks>
		/// If the metadata map does not exist the method returns without making changes.
		/// Cache for the metadata map is cleared before and after the update to ensure consistency.
		/// </remarks>
		public static void SetMetadataSupportData(long metadataMapId, MetadataMapSupportDataTypes dataType, string data)
		{
			// verify the metadata map exists
			MetadataMap? metadataMap = GetMetadataMap(metadataMapId).Result;
			if (metadataMap == null)
			{
				return;
			}

			// clear the cache for this metadata map if present
			DatabaseMemoryCache.RemoveCacheObject("MetadataMap_" + metadataMapId.ToString());

			// update the metadata map
			Database db = new Database(Database.databaseType.MySql, Config.DatabaseConfiguration.ConnectionString);
			string sql = "";
			Dictionary<string, object> dbDict = new Dictionary<string, object>()
			{
				{ "@metadataMapId", metadataMapId },
				{ "@data", data }
			};

			switch (dataType)
			{
				case MetadataMapSupportDataTypes.UserManualLink:
					sql = "UPDATE MetadataMap SET UserManualLink = @data WHERE Id = @metadataMapId;";
					db.ExecuteCMD(sql, dbDict);
					RefreshNotificationSignal.MarkMetadataChanged();
					break;
			}

			// clear the cache for this metadata map if present
			DatabaseMemoryCache.RemoveCacheObject("MetadataMap_" + metadataMapId.ToString());
		}

		/// <summary>
		/// Get the Id of the MetadataMap for the provided metadata source, and source id
		/// </summary>
		/// <param name="sourceType">
		/// The type of the metadata source.
		/// </param>
		/// <param name="sourceId">
		/// The ID of the metadata source.
		/// </param>
		/// <returns>
		/// The ID of the MetadataMap, or null if it does not exist.
		/// </returns>
		public static long? GetMetadataMapIdFromSourceId(FileSignature.MetadataSources sourceType, long sourceId, bool preferred = true)
		{
			// check the cache first
			long? cachedMetadataMapId = (long?)DatabaseMemoryCache.GetCacheObject("MetadataMapId_" + sourceType.ToString() + "_" + sourceId.ToString() + "_" + preferred.ToString());
			if (cachedMetadataMapId != null)
			{
				return cachedMetadataMapId;
			}

			Database db = new Database(Database.databaseType.MySql, Config.DatabaseConfiguration.ConnectionString);
			string sql = "";
			Dictionary<string, object> dbDict = new Dictionary<string, object>()
			{
				{ "@sourceType", sourceType },
				{ "@sourceId", sourceId },
				{ "@preferred", true }
			};
			DataTable dt = new DataTable();

			string preferredSql = preferred ? "AND Preferred = @preferred" : "";

			if (sourceId == -1)
			{
				return null;
			}

			sql = "SELECT ParentMapId FROM MetadataMapBridge WHERE MetadataSourceType = @sourceType AND MetadataSourceId = @sourceId " + preferredSql + " LIMIT 1;";
			dt = db.ExecuteCMD(sql, dbDict);

			if (dt.Rows.Count > 0)
			{
				// add to cache
				DatabaseMemoryCache.SetCacheObject("MetadataMapId_" + sourceType.ToString() + "_" + sourceId.ToString() + "_" + preferred.ToString(), (long)dt.Rows[0]["ParentMapId"], 3600);

				return (long)dt.Rows[0]["ParentMapId"];
			}

			return null;
		}

		/// <summary>
		/// Get metadata map ids associated with the provided metadata map id
		/// </summary>
		/// <param name="metadataMapId"></param>
		/// <returns></returns>
		public static async Task<List<long>> GetAssociatedMetadataMapIds(long metadataMapId)
		{
			// check the cache first
			List<long>? cachedMetadataMap = (List<long>?)DatabaseMemoryCache.GetCacheObject("AssociatedMetadataMapIds_" + metadataMapId.ToString());
			if (cachedMetadataMap != null)
			{
				return cachedMetadataMap;
			}

			Database db = new Database(Database.databaseType.MySql, Config.DatabaseConfiguration.ConnectionString);
			string sql = "";
			Dictionary<string, object> dbDict = new Dictionary<string, object>()
			{
				{ "@metadataMapId", metadataMapId }
			};

			// join the bridge table directly so idx_MetadataPreferredSource can be used (the view + NULLIF forced a nested-loop scan)
			sql = "SELECT DISTINCT `B1`.`ParentMapId` AS `Id` FROM `MetadataMapBridge` `B` JOIN `MetadataMapBridge` `B1` ON `B1`.`MetadataSourceId` = `B`.`MetadataSourceId` AND `B1`.`Preferred` = 1 WHERE `B`.`ParentMapId` = @metadataMapId AND `B`.`Preferred` = 1 AND `B`.`MetadataSourceId` <> -1;";
			DataTable dt = await db.ExecuteCMDAsync(sql, dbDict);

			List<long> metadataMapIds = new List<long>();
			foreach (DataRow dr in dt.Rows)
			{
				long associatedMetadataMapId = (long)dr["Id"];
				if (!metadataMapIds.Contains(associatedMetadataMapId))
				{
					metadataMapIds.Add(associatedMetadataMapId);
				}
			}

			// add to cache
			DatabaseMemoryCache.SetCacheObject("AssociatedMetadataMapIds_" + metadataMapId.ToString(), metadataMapIds, 3600);

			return metadataMapIds;
		}

		Database db = new Database(Database.databaseType.MySql, Config.DatabaseConfiguration.ConnectionString);

		public async Task RefreshPlatforms(bool forceRefresh = false)
		{
			if (forceRefresh)
			{
				// break out early if the last forced refresh was within the last 24 hours
				DateTime lastForcedRefresh = Config.ReadSetting<DateTime>("LastPlatformMetadataForceRefresh", DateTime.MinValue);
				if ((DateTime.UtcNow - lastForcedRefresh).TotalHours < 24)
				{
					return;
				}
			}

			using var refreshExpiredScope = Plugins.MetadataProviders.MetadataRefreshScope.BeginRefreshExpired(forceRefresh);

			FileSignature.MetadataSources metadataSource = FileSignature.MetadataSources.None;

			// update platform metadata
			string sql = "SELECT Id, `Name` FROM Metadata_Platform WHERE `SourceId` = @sourceId;";
			Dictionary<string, object> dbDict = new Dictionary<string, object>()
			{
				{ "@sourceId", 0 }
			};
			DataTable dt = await db.ExecuteCMDAsync(sql, dbDict);

			int StatusCounter = 1;
			foreach (DataRow dr in dt.Rows)
			{
				SetStatus(StatusCounter, dt.Rows.Count, "Refreshing metadata for platform " + dr["name"]);

				try
				{
					Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.metadatarefresh_refreshing_metadata_for_platform, new string[] { StatusCounter.ToString(), dt.Rows.Count.ToString(), dr["name"].ToString(), dr["id"].ToString() });

					// fetch the platform metadata
					Platform? platform = await Metadata.Platforms.GetPlatform((long)dr["id"], metadataSource, forceRefresh);

					// fetch the platform metadata from Hasheous
					if ((long)dr["id"] != 0)
					{
						if (Config.MetadataConfiguration.SignatureSource == HasheousClient.Models.MetadataModel.SignatureSources.Hasheous)
						{
							await Hasheous.PopulateHasheousPlatformData((long)dr["id"]);
						}
					}
					else
					{
						// set the platform to unknown
						sql = "UPDATE Metadata_Platform SET Name = 'Unknown Platform', Slug = 'unknown', PlatformLogo = 0 WHERE Id = 0;";
						await db.ExecuteCMDAsync(sql);
					}

					if (platform?.Versions != null)
					{
						foreach (long platformVersionId in platform.Versions)
						{
							await Metadata.PlatformVersions.GetPlatformVersion(metadataSource, platformVersionId);
						}
					}

					// force platformLogo refresh
					if (platform != null && platform.PlatformLogo > 0)
					{
						var platformLogo = await Metadata.PlatformLogos.GetPlatformLogo(platform.PlatformLogo, metadataSource);

						// get platform images if they don't exist or if forceRefresh is true
						if (platformLogo != null && (platformLogo.Url == null || forceRefresh == true))
						{
							string imagePath = await PlatformLogos.GetPlatformLogoImage(platform, platformLogo, metadataSource);
						}

					}
				}
				catch (Exception ex)
				{
					Logging.LogKey(Logging.LogType.Critical, Logging.LogMessage.metadatarefresh_error_refreshing_metadata_for_platform, new string[] { dr["name"].ToString() }, ex);
				}

				StatusCounter += 1;
			}
			ClearStatus();

			if (forceRefresh)
			{
				// update the last platform metadata force refresh timestamp
				Config.SetSetting<DateTime>("LastPlatformMetadataForceRefresh", DateTime.UtcNow);
			}
		}

		public async Task RefreshSignatures(bool forceRefresh = false)
		{
			// update rom signatures - only valid if Haseheous is enabled
			if (Config.MetadataConfiguration.SignatureSource == MetadataModel.SignatureSources.Hasheous)
			{
				// get all ROMs in the database
				string sql = "SELECT * FROM view_Games_Roms WHERE DateUpdated < @LastUpdateThreshold;";
				// set @LastUpdateThreshold to a random date between 14 and 30 days in the past
				Dictionary<string, object> dbDict = new Dictionary<string, object>()
				{
					{ "LastUpdateThreshold", DateTime.UtcNow.AddDays(-new Random().Next(14, 30)) }
				};
				if (forceRefresh == true)
				{
					// set the LastUpdateThreshold to the current time
					dbDict["LastUpdateThreshold"] = DateTime.UtcNow; // force refresh all ROMs

					// clear hasheous cache
					string hasheousCachePath = Config.LibraryConfiguration.LibraryMetadataDirectory_Hasheous();
					// delete all *.json files in the hasheous cache directory
					if (Directory.Exists(hasheousCachePath))
					{
						foreach (string file in Directory.GetFiles(hasheousCachePath, "*.json"))
						{
							try
							{
								File.Delete(file);
							}
							catch (Exception ex)
							{
								Logging.LogKey(Logging.LogType.Warning, Logging.LogMessage.metadatarefresh_failed_to_delete_file_from_hasheous_cache_directory, new string[] { file }, ex);
							}
						}
					}
				}
				DataTable dt = await db.ExecuteCMDAsync(sql, dbDict);

				int StatusCounter = 1;
				foreach (DataRow dr in dt.Rows)
				{
					await _RefreshSignature(dt, dr, StatusCounter, forceRefresh);
					StatusCounter += 1;
				}
				ClearStatus();
			}
		}

		/// <summary>
		/// Refreshes the signature for a single ROM identified by its MetadataMapId. Used to refresh metadata for a specific game/ROM after a manual metadata update or when triggered from the game details page.
		/// </summary>
		/// <param name="MetadataMapId">The MetadataMapId of the ROM to refresh.</param>
		/// <param name="forceRefresh">Whether to force a refresh of the signature.</param>
		public async Task RefreshSignature(long MetadataMapId, bool forceRefresh = false)
		{
			string sql = "SELECT * FROM view_Games_Roms WHERE MetadataMapId = @MetadataMapId;";
			Dictionary<string, object> dbDict = new Dictionary<string, object>()
			{
				{ "@MetadataMapId", MetadataMapId }
			};
			DataTable dt = await db.ExecuteCMDAsync(sql, dbDict);

			foreach (DataRow dr in dt.Rows)
			{
				await _RefreshSignature(dt, dr, 1, forceRefresh);
			}
		}

		private async Task _RefreshSignature(DataTable dt, DataRow dr, int StatusCounter = 1, bool forceRefresh = false)
		{
			SetStatus(StatusCounter, dt.Rows.Count, "Refreshing signature for ROM " + dr["Name"]);

			try
			{
				Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.metadatarefresh_refreshing_signature_for_rom, new string[] { StatusCounter.ToString(), dt.Rows.Count.ToString(), dr["Name"].ToString(), dr["Id"].ToString() });

				FileSignature fileSignature = new FileSignature();
				GameLibrary.LibraryItem library = await GameLibrary.GetLibrary((int)dr["LibraryId"]);
				FileHash fileHash;

				bool forceRehash = false;

				if (dr["DateHashed"] == DBNull.Value)
				{
					forceRehash = true;
					Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.metadatarefresh_date_hashed_is_null_for_rom_forcing_hash_refresh, new string[] { dr["Name"].ToString() });
				}
				else
				{
					// DateHashed is not null, but check if it's older than 90 days. If it is, set forceRehash to true to recalculate the hash.
					DateTime dateHashed = (DateTime)dr["DateHashed"];
					if (dateHashed < DateTime.UtcNow.AddDays(-90))
					{
						forceRehash = true;
						Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.metadatarefresh_date_hashed_is_older_than_90_days_for_rom_forcing_hash_refresh, new string[] { dr["Name"].ToString() });
					}
				}

				if (!forceRehash)
				{
					// get the hash of the ROM from the datarow
					string? md5 = dr["MD5"] == DBNull.Value ? null : dr["MD5"].ToString();
					string? sha1 = dr["SHA1"] == DBNull.Value ? null : dr["SHA1"].ToString();
					string? sha256 = dr["SHA256"] == DBNull.Value ? null : dr["SHA256"].ToString();
					string? crc = dr["CRC"] == DBNull.Value ? null : dr["CRC"].ToString();
					HashObject hash = new HashObject();
					if (
						md5 != null && md5 != "" &&
						sha1 != null && sha1 != "" &&
						sha256 != null && sha256 != "" &&
						crc != null && crc != ""
					)
					{
						hash.md5hash = md5;
						hash.sha1hash = sha1;
						hash.sha256hash = sha256;
						hash.crc32hash = crc;
					}
					else
					{
						Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.metadatarefresh_missing_one_or_more_hashes_recalculating_hashes, new string[] { dr["Name"].ToString() });
						hash = new HashObject(dr["Path"].ToString());
					}

					// get the attributes for the ROM from the datarow
					// it is a JSON string in the database, so deserialize it into a Dictionary<string, object>
					// The entry we're interested in is "ZipContents", the value of which is a List<ArchiveData> object, which contains the file names and hashes of the contents of the ZIP file if the ROM is a ZIP archive
					Dictionary<string, object>? attributes = dr["Attributes"] == DBNull.Value ? null : Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, object>>(dr["Attributes"].ToString() ?? "{}");
					List<ArchiveData>? zipContents = null;
					if (attributes != null && attributes.ContainsKey("ZipContents"))
					{
						zipContents = Newtonsoft.Json.JsonConvert.DeserializeObject<List<ArchiveData>>(attributes["ZipContents"].ToString() ?? "[]");
					}

					// get the signature for the ROM
					FileInfo fi = new FileInfo(dr["Path"].ToString());
					fileHash = new FileHash()
					{
						Hash = hash,
						Library = library,
						FileName = dr["RelativePath"].ToString() ?? fi.Name,
						FileExtension = Path.GetExtension(fi.Name),
						ArchiveContents = zipContents != null ? zipContents : new List<ArchiveData>()
					};
				}
				else
				{
					// if forceRehash is true, recalculate the hash of the ROM and ignore the hash values in the datarow
					Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.metadatarefresh_force_refresh_recalculated_hashes_for_rom, new string[] { dr["Name"].ToString() });
					fileHash = await FileSignature.GetFileHashesAsync(library, dr["Path"].ToString());

					// update the DateHashed column in the database for this ROM
					string sql = "UPDATE Games_Roms SET DateHashed = @DateHashed WHERE Id = @romId;";
					Dictionary<string, object> dbDict = new Dictionary<string, object>()
					{
						{ "@DateHashed", DateTime.UtcNow },
						{ "@romId", (long)dr["Id"] }
					};
					await db.ExecuteCMDAsync(sql, dbDict);
				}
				var (_, signature) = await fileSignature.GetFileSignatureAsync(library, fileHash);

				// validate the signature - if it is invalid, skip the rest of the loop
				// validation rules: 1) signature must not be null, 2) signature must have a platform ID
				if (signature == null || signature.Flags.PlatformId == null)
				{
					Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.metadatarefresh_signature_invalid_skipping_metadata_refresh, new string[] { dr["Name"].ToString() });
					StatusCounter += 1;
					return;
				}

				// update the signature in the database
				Platform? signaturePlatform = await Metadata.Platforms.GetPlatform((long)signature.Flags.PlatformId);
				long originalPlatformId = dr["PlatformId"] != DBNull.Value ? (long)dr["PlatformId"] : 0;
				// if the signaturePlatform id is 0, check to see if the item already has a platform id and use that. We should only ever change the platform id automatically if it's currently 0, as 0 is our placeholder for unknown platform and we don't want to overwrite a valid platform with unknown.
				if (originalPlatformId != 0 && signaturePlatform != null && signaturePlatform.Id == 0)
				{
					signaturePlatform = await Metadata.Platforms.GetPlatform(originalPlatformId);
					if (signaturePlatform != null)
					{
						if (signature.MetadataSources.Platforms.Count == 0)
						{
							signature.MetadataSources.AddPlatform((long)signaturePlatform.Id, signaturePlatform.Name, FileSignature.MetadataSources.None);
						}
						else
						{
							foreach (var platformSource in signature.MetadataSources.Platforms)
							{
								if (platformSource.Id == 0)
								{
									platformSource.Id = (long)signaturePlatform.Id;
									platformSource.Name = signaturePlatform.Name;
								}
							}
						}
					}
				}
				if (signature.Flags.GameId == 0)
				{
					HasheousClient.Models.Metadata.IGDB.Game? discoveredGame = await ImportGame.SearchForGame(signature, signature.Flags.PlatformId, false);
					if (discoveredGame != null && discoveredGame.Id != null)
					{
						signature.MetadataSources.AddGame((long)discoveredGame.Id, discoveredGame.Name, FileSignature.MetadataSources.IGDB);
					}
				}
				await ImportGame.StoreGame(library, fileHash, signature, signaturePlatform, fileHash.FullFilePath, (long)dr["Id"], false);
			}
			catch (Exception ex)
			{
				Logging.LogKey(Logging.LogType.Critical, Logging.LogMessage.metadatarefresh_error_refreshing_metadata_for_rom, new string[] { dr["Name"].ToString() }, ex);
			}
		}

		public async Task RefreshGames(bool forceRefresh = false)
		{
			// the scheduled refresh is the only place expired content is allowed to be refreshed from remote sources
			using var refreshExpiredScope = gaseous_server.Classes.Plugins.MetadataProviders.MetadataRefreshScope.BeginRefreshExpired(forceRefresh);

			string sql = "";

			// update game metadata
			sql = "SELECT DISTINCT `Id`, `SignatureGameName` AS `Name` FROM gaseous.view_MetadataMap;";
			DataTable dt = await db.ExecuteCMDAsync(sql);

			int StatusCounter = 1;
			foreach (DataRow dr in dt.Rows)
			{
				SetStatus(StatusCounter, dt.Rows.Count, "Refreshing metadata for game " + dr["name"]);

				MetadataMap? metadataMap = await GetMetadataMap((long)dr["Id"]);
				if (metadataMap != null)
				{
					await _RefreshSpecificGame(metadataMap, forceRefresh);
				}

				StatusCounter += 1;
			}
			ClearStatus();
		}

		static List<Dictionary<string, object>> inProgressRefreshes = new List<Dictionary<string, object>>();
		public async Task RefreshSpecificGameAsync(long metadataMapId, bool forceRefresh)
		{
			using var refreshExpiredScope = Plugins.MetadataProviders.MetadataRefreshScope.BeginRefreshExpired(forceRefresh);

			// get the metadata map for the game
			string sql = @"
			SELECT DISTINCT `Id`, SignatureGameName AS `Name` FROM gaseous.view_MetadataMap WHERE `Id` = @metadataMapId;
			";
			Dictionary<string, object> dbDict = new Dictionary<string, object>()
			{
				{ "@metadataMapId", metadataMapId }
			};
			DataTable dt = await db.ExecuteCMDAsync(sql, dbDict);

			foreach (DataRow dr in dt.Rows)
			{
				// check if the game is already in progress
				if (inProgressRefreshes.Any(x => x["Id"].ToString() == dr["Id"].ToString()))
				{
					Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.metadatarefresh_skipping_metadata_refresh_for_game_already_in_progress, new string[] { dr["Name"].ToString(), dr["Id"].ToString() });
					continue;
				}

				// add the game to the in progress list
				inProgressRefreshes.Add(new Dictionary<string, object>()
				{
					{ "Id", dr["Id"] },
					{ "Name", dr["Name"] }
				});

				// refresh the game metadata
				MetadataMap? metadataMap = await GetMetadataMap((long)dr["Id"]);
				if (metadataMap != null)
				{
					await _RefreshSpecificGame(metadataMap, forceRefresh);
				}

				// remove the game from the in progress list
				inProgressRefreshes.RemoveAll(x => x["Id"].ToString() == dr["Id"].ToString());
			}
		}

		async Task _RefreshSpecificGame(MetadataMap metadataItem, bool forceRefresh)
		{
			if (metadataItem == null)
			{
				Logging.LogKey(Logging.LogType.Warning, Logging.LogMessage.metadatarefresh_metadata_item_null_skipping_refresh);
				return;
			}

			if (metadataItem.MetadataMapItems == null || metadataItem.MetadataMapItems.Count == 0)
			{
				Logging.LogKey(Logging.LogType.Warning, Logging.LogMessage.metadatarefresh_metadata_item_has_no_metadata_map_items_skipping_refresh);
				return;
			}

			foreach (MetadataMap.MetadataMapItem item in metadataItem.MetadataMapItems)
			{
				// skip unsupported metadata sources
				List<FileSignature.MetadataSources> BlockedMetadataSource = new List<FileSignature.MetadataSources>
				{
					FileSignature.MetadataSources.None,
					FileSignature.MetadataSources.RetroAchievements,
					FileSignature.MetadataSources.EpicGameStore,
					FileSignature.MetadataSources.GiantBomb,
					FileSignature.MetadataSources.GOG,
					FileSignature.MetadataSources.Steam,
					FileSignature.MetadataSources.SteamGridDb,
					FileSignature.MetadataSources.Wikipedia,
					FileSignature.MetadataSources.Unknown,

					FileSignature.MetadataSources.IGDB,
					FileSignature.MetadataSources.TheGamesDb
				};
				if (BlockedMetadataSource.Contains(item.SourceType))
				{
					continue;
				}

				// check configured metadata sources and skip if not configured
				if (!Metadata.Metadata.MetadataProviders.Any(p => p.SourceType == item.SourceType))
				{
					continue;
				}

				await EnsureBundleForMetadataRefresh(item, forceRefresh);

				Logging.LogKey(Logging.LogType.Information, Logging.LogMessage.metadatarefresh_refreshing_metadata_for_game_using_source_with_source_id, new string[] { metadataItem.SignatureGameName, metadataItem.Id.ToString(), item.SourceType.ToString(), item.SourceId.ToString() });
				Game? game = await Metadata.Games.GetGame(item.SourceType, item.SourceId, true, forceRefresh);

				// get supporting metadata
				if (game != null)
				{
					if (game.AgeRatings != null)
					{
						foreach (long ageRatingId in game.AgeRatings)
						{
							AgeRating? ageRating = await Metadata.AgeRatings.GetAgeRating(item.SourceType, ageRatingId);
							if (ageRating != null)
							{
								await Metadata.AgeRatingOrganizations.GetAgeRatingOrganization(item.SourceType, (long)ageRating.Organization);
								if (ageRating.RatingCategory != null)
								{
									await Metadata.AgeRatingCategorys.GetAgeRatingCategory(item.SourceType, (long)ageRating.RatingCategory);
								}
								if (ageRating.RatingContentDescriptions != null)
								{
									foreach (long ageRatingContentDescriptionId in ageRating.RatingContentDescriptions)
									{
										await Metadata.AgeRatingContentDescriptions.GetAgeRatingContentDescriptions(item.SourceType, ageRatingContentDescriptionId);
									}
								}
							}
						}

					}
					if (game.AlternativeNames != null)
					{
						foreach (long alternateNameId in game.AlternativeNames)
						{
							await Metadata.AlternativeNames.GetAlternativeNames(item.SourceType, alternateNameId);
						}
					}
					if (game.Artworks != null)
					{
						foreach (long artworkId in game.Artworks)
						{
							await Metadata.Artworks.GetArtwork(item.SourceType, artworkId);
							await ImageHandling.GameImage((long)game.MetadataMapId, item.SourceType, ImageType.Artwork, artworkId, Plugins.PluginManagement.ImageResize.ImageSize.original);
						}
					}
					if (game.Cover != null)
					{
						await Metadata.Covers.GetCover(item.SourceType, (long?)game.Cover);
						await ImageHandling.GameImage((long)game.MetadataMapId, item.SourceType, ImageType.Cover, game.Cover, Plugins.PluginManagement.ImageResize.ImageSize.original);
					}
					if (game.GameModes != null)
					{
						foreach (long gameModeId in game.GameModes)
						{
							await Metadata.GameModes.GetGame_Modes(item.SourceType, gameModeId);
						}
					}
					if (game.Genres != null)
					{
						foreach (long genreId in game.Genres)
						{
							await Metadata.Genres.GetGenres(item.SourceType, genreId);
						}
					}
					if (game.GameLocalizations != null)
					{
						foreach (long gameLocalizationId in game.GameLocalizations)
						{
							GameLocalization? gameLocalization = await Metadata.GameLocalizations.GetGame_Localization(item.SourceType, gameLocalizationId);

							if (gameLocalization != null)
							{
								if (gameLocalization.Cover != null)
								{
									await Metadata.Covers.GetCover(item.SourceType, (long)gameLocalization.Cover);
								}

								if (gameLocalization.Region != null)
								{
									await Metadata.Regions.GetGame_Region(item.SourceType, (long)gameLocalization.Region);
								}
							}
						}
					}
					if (game.Videos != null)
					{
						foreach (long gameVideoId in game.Videos)
						{
							await Metadata.GamesVideos.GetGame_Videos(item.SourceType, gameVideoId);
						}
					}
					if (game.MultiplayerModes != null)
					{
						foreach (long multiplayerModeId in game.MultiplayerModes)
						{
							await Metadata.MultiplayerModes.GetGame_MultiplayerModes(item.SourceType, multiplayerModeId);
						}
					}
					if (game.PlayerPerspectives != null)
					{
						foreach (long playerPerspectiveId in game.PlayerPerspectives)
						{
							await Metadata.PlayerPerspectives.GetGame_PlayerPerspectives(item.SourceType, playerPerspectiveId);
						}
					}
					if (game.ReleaseDates != null)
					{
						foreach (long releaseDateId in game.ReleaseDates)
						{
							await Metadata.ReleaseDates.GetReleaseDates(item.SourceType, releaseDateId);
						}
					}
					if (game.Screenshots != null)
					{
						foreach (long screenshotId in game.Screenshots)
						{
							await Metadata.Screenshots.GetScreenshotAsync(item.SourceType, screenshotId);
							await ImageHandling.GameImage((long)game.MetadataMapId, item.SourceType, ImageType.Screenshot, screenshotId, Plugins.PluginManagement.ImageResize.ImageSize.original);
						}
					}
					if (game.Themes != null)
					{
						foreach (long themeId in game.Themes)
						{
							await Metadata.Themes.GetGame_ThemesAsync(item.SourceType, themeId);
						}
					}
					if (game.Collections != null)
					{
						foreach (long collectionId in game.Collections)
						{
							await Metadata.Collections.GetCollections(item.SourceType, collectionId);
						}
					}
					if (game.Franchise != null)
					{
						await Metadata.Franchises.GetFranchises(item.SourceType, (long?)game.Franchise);
					}
					if (game.Franchises != null)
					{
						foreach (long franchiseId in game.Franchises)
						{
							await Metadata.Franchises.GetFranchises(item.SourceType, franchiseId);
						}
					}
					if (game.ExternalGames != null)
					{
						foreach (long externalGameId in game.ExternalGames)
						{
							await Metadata.ExternalGames.GetExternalGames(item.SourceType, externalGameId);
						}
					}
					if (game.InvolvedCompanies != null)
					{
						foreach (long involvedCompanyId in game.InvolvedCompanies)
						{
							InvolvedCompany? involvedCompany = await Metadata.InvolvedCompanies.GetInvolvedCompanies(item.SourceType, involvedCompanyId);
							if (involvedCompany?.Company != null)
							{
								Company? company = await Metadata.Companies.GetCompanies(item.SourceType, (long?)involvedCompany.Company);
								if (company?.Logo != null)
								{
									await Metadata.CompanyLogos.GetCompanyLogo(item.SourceType, (long?)company.Logo, "");
								}
							}
						}
					}
				}
			}

			// the age group spans every source of the map, so it is calculated once all sources are refreshed
			await Metadata.AgeGroups.RefreshMapAgeGroupAsync(metadataItem.Id);
		}

		private static async Task EnsureBundleForMetadataRefresh(MetadataMap.MetadataMapItem item, bool forceRefresh)
		{
			if (item.SourceType != FileSignature.MetadataSources.IGDB)
			{
				return;
			}

			var provider = Metadata.Metadata.MetadataProviders.FirstOrDefault(x => x.SourceType == item.SourceType);
			if (provider?.ProxyProvider is gaseous_server.Classes.Plugins.MetadataProviders.HasheousIGDBProxyProvider hasheousProxy)
			{
				if (item.SourceId != null)
				{
					bool forceDownload = forceRefresh;
					if (!forceDownload && gaseous_server.Classes.Plugins.MetadataProviders.MetadataRefreshScope.RefreshExpired)
					{
						// the bundle is only re-downloaded when the stored game has expired
						var storage = new gaseous_server.Classes.Plugins.MetadataProviders.Storage(item.SourceType);
						forceDownload = await storage.GetCacheStatusAsync("Game", (long)item.SourceId) == gaseous_server.Classes.Plugins.MetadataProviders.Storage.CacheStatus.Expired;
					}

					await hasheousProxy.EnsureGameBundleAsync((long)item.SourceId, forceDownload);
				}
			}
		}

		/// <summary>
		/// Refreshes the ROM count for a single metadata map.
		/// </summary>
		/// <param name="metadataMapId">
		/// The metadata map identifier to recalculate.
		/// </param>
		public static void UpdateRomCount(long metadataMapId)
		{
			if (metadataMapId <= 0)
			{
				return;
			}

			string sql = @"
UPDATE `MetadataMap`
        LEFT JOIN
    (SELECT 
        `MetadataMapId`, COUNT(`Id`) AS `RomCount`
    FROM
        `Games_Roms`
    WHERE
        `MetadataMapId` = @metadataMapId
    GROUP BY `MetadataMapId`) AS `RomCounter` ON `MetadataMap`.`Id` = `RomCounter`.`MetadataMapId`
SET 
    `MetadataMap`.`RomCount` = IFNULL(`RomCounter`.`RomCount`, 0)
WHERE
    `MetadataMap`.`Id` = @metadataMapId;";
			Database db = new Database(Database.databaseType.MySql, Config.DatabaseConfiguration.ConnectionString);
			db.ExecuteNonQuery(sql, new Dictionary<string, object>()
			{
				{ "metadataMapId", metadataMapId }
			});
		}

		/// <summary>
		/// Refreshes the ROM counts for the provided metadata maps.
		/// </summary>
		/// <param name="metadataMapIds">
		/// The metadata map identifiers to recalculate.
		/// </param>
		public static void UpdateRomCounts(IEnumerable<long> metadataMapIds)
		{
			if (metadataMapIds == null)
			{
				return;
			}

			foreach (long metadataMapId in metadataMapIds.Distinct())
			{
				UpdateRomCount(metadataMapId);
			}
		}

		/// <summary>
		/// Updates the ROM counts for each metadata map in the database.
		/// </summary>
		public void UpdateRomCounts()
		{
			string sql = @"
UPDATE `MetadataMap`
		LEFT JOIN
    (SELECT 
		`MetadataMapId`, COUNT(`Id`) AS `RomCount`
    FROM
		`Games_Roms`
	GROUP BY `MetadataMapId`) AS `RomCounter` ON `MetadataMap`.`Id` = `RomCounter`.`MetadataMapId` 
SET 
	`MetadataMap`.`RomCount` = IFNULL(`RomCounter`.`RomCount`, 0);";
			Database db = new Database(Database.databaseType.MySql, Config.DatabaseConfiguration.ConnectionString);
			db.ExecuteNonQuery(sql);
		}

		/// <summary>
		/// Ensures that all metadata maps in the database have a non-null and non-empty value for the `SignatureGameNameThe` column. This method checks for any metadata maps where the `SignatureGameNameThe` is either NULL or an empty string and can be used to identify and correct missing or incomplete metadata entries.
		/// </summary>
		public async Task EnsureAllMetadataMapsHaveNameThe()
		{
			string sql = @"SELECT * FROM MetadataMap WHERE (`SignatureGameName` IS NOT NULL AND `SignatureGameName` <> '') AND (`SignatureGameNameThe` IS NULL OR `SignatureGameNameThe` = '');";
			Database db = new Database(Database.databaseType.MySql, Config.DatabaseConfiguration.ConnectionString);

			DataTable dt = await db.ExecuteCMDAsync(sql);

			foreach (DataRow row in dt.Rows)
			{
				long metadataMapId = (long)row["Id"];
				if (row["SignatureGameName"] == DBNull.Value || string.IsNullOrEmpty(row["SignatureGameName"].ToString()))
				{
					continue; // Skip if SignatureGameName is null or empty
				}
				string standardName = (string)row["SignatureGameName"];

				string nameThe = standardName;
				if (!string.IsNullOrEmpty(standardName))
				{
					// Check if the standard name starts with "The " (case-insensitive)
					if (standardName.StartsWith("The ", StringComparison.OrdinalIgnoreCase))
					{
						// Move "The" to the end of the name
						nameThe = standardName.Substring(4).Trim() + ", The";
					}
					else
					{
						// otherwise, do nothing
						nameThe = standardName;
					}

					// Update the database with the new value for SignatureGameNameThe
					string updateSql = @"UPDATE MetadataMap SET `SignatureGameNameThe` = @nameThe WHERE `Id` = @metadataMapId;";
					Dictionary<string, object> dbDict = new Dictionary<string, object>()
					{
						{ "@nameThe", nameThe },
						{ "@metadataMapId", metadataMapId }
					};
					await db.ExecuteCMDAsync(updateSql, dbDict);
				}
			}
		}
	}
}

