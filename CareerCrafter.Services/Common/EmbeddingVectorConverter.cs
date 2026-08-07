using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace CareerCrafter.Services.Common
{
    /// <summary>
    /// Shared (de)serialization and vector math for the project's embedding-storage convention
    /// (Phase 2 / T12 decision: JSON arrays in an nvarchar(max) column, cosine similarity computed
    /// in application code). Used by both the embedding-generation services (JobEmbeddingService,
    /// SkillEmbeddingService) and the matching service, so the JSON shape is defined in exactly
    /// one place.
    /// </summary>
    public static class EmbeddingVectorConverter
    {
        public static string Serialize(float[] vector)
        {
            return JsonSerializer.Serialize(vector);
        }

        /// <summary>Returns null if the column is empty or the stored JSON is malformed.</summary>
        public static float[]? Deserialize(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;

            try
            {
                return JsonSerializer.Deserialize<float[]>(json);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        public static double CosineSimilarity(float[] a, float[] b)
        {
            if (a.Length == 0 || b.Length == 0 || a.Length != b.Length)
                return 0;

            double dot = 0, normA = 0, normB = 0;
            for (var i = 0; i < a.Length; i++)
            {
                dot += a[i] * b[i];
                normA += a[i] * a[i];
                normB += b[i] * b[i];
            }

            if (normA == 0 || normB == 0)
                return 0;

            return dot / (Math.Sqrt(normA) * Math.Sqrt(normB));
        }

        /// <summary>
        /// Averages multiple embeddings into one vector (e.g. a candidate's individual skill
        /// embeddings into one profile-level vector for comparison against a job embedding).
        /// Vectors with a dimension mismatched from the first one seen are dropped defensively
        /// rather than throwing — they'd otherwise poison the mean silently.
        /// </summary>
        public static float[]? MeanPool(IEnumerable<float[]?> vectors)
        {
            var list = vectors.Where(v => v != null && v.Length > 0).Select(v => v!).ToList();
            if (list.Count == 0)
                return null;

            var dimension = list[0].Length;
            list = list.Where(v => v.Length == dimension).ToList();
            if (list.Count == 0)
                return null;

            var mean = new float[dimension];
            foreach (var vector in list)
            {
                for (var i = 0; i < dimension; i++)
                    mean[i] += vector[i];
            }

            for (var i = 0; i < dimension; i++)
                mean[i] /= list.Count;

            return mean;
        }
    }
}
