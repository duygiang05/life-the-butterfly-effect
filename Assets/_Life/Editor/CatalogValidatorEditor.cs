using System;
using System.IO;
using Life.Domain.Events;
using Life.Infrastructure.Catalog;
using UnityEditor;
using UnityEngine;

namespace Life.Editor
{
    /// <summary>
    /// Editor batchmode entry point for JSON gameplay catalog validation (GDD Section 16.2).
    /// Throws on any validation error so Unity exits non-zero.
    /// </summary>
    public static class CatalogValidator
    {
        [MenuItem("LIFE/7. Validate Gameplay Catalog")]
        public static void Run()
        {
            string catalogDir = Path.Combine(UnityEngine.Application.streamingAssetsPath, "LifeCatalog");
            if (!Directory.Exists(catalogDir))
            {
                throw new DirectoryNotFoundException("Catalog directory not found: " + catalogDir);
            }

            FileCatalogRepository repo = new FileCatalogRepository(catalogDir);
            GameCatalog catalog = repo.LoadCatalog();
            CatalogValidationResult res = Life.Domain.Events.CatalogValidator.Validate(catalog);

            if (!res.IsValid)
            {
                for (int i = 0; i < res.Errors.Count; i++)
                {
                    Debug.LogError("[LIFE.CatalogValidator] " + res.Errors[i]);
                }
                throw new InvalidOperationException("Catalog validation failed with " + res.Errors.Count + " error(s).");
            }

            Debug.Log("[LIFE.CatalogValidator] PASSED: " + catalog.Locations.Count + " locations, " +
                      catalog.Npcs.Count + " NPCs, " + catalog.Activities.Count + " activities, " +
                      catalog.Events.Count + " events (version=" + catalog.CatalogVersion + ").");
        }
    }
}
