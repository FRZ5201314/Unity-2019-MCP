using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityMcp.Models;
using UnityMcp.Utils;

namespace UnityMcp.Commands
{
    public static class PhysicsCommands
    {
        public static object GetBounds(Dictionary<string, object> parameters)
        {
            var path = ParamUtil.RequiredString(parameters, "path");
            var go = GameObjectPathUtil.Find(path);
            if (go == null)
            {
                throw new KeyNotFoundException("GameObject not found: " + path);
            }

            var renderers = go.GetComponentsInChildren<Renderer>();
            var colliders = go.GetComponentsInChildren<Collider>();

            if (renderers.Length == 0 && colliders.Length == 0)
            {
                return new
                {
                    hasBounds = false,
                    path = path,
                    position = DtoUtil.ToVector3Dto(go.transform.position)
                };
            }

            Bounds combined = new Bounds();
            bool initialized = false;

            foreach (var r in renderers)
            {
                if (!initialized)
                {
                    combined = r.bounds;
                    initialized = true;
                }
                else
                {
                    combined.Encapsulate(r.bounds);
                }
            }

            if (!initialized)
            {
                foreach (var c in colliders)
                {
                    if (!initialized)
                    {
                        combined = c.bounds;
                        initialized = true;
                    }
                    else
                    {
                        combined.Encapsulate(c.bounds);
                    }
                }
            }

            return new
            {
                hasBounds = true,
                path = path,
                center = DtoUtil.ToVector3Dto(combined.center),
                size = DtoUtil.ToVector3Dto(combined.size),
                extents = DtoUtil.ToVector3Dto(combined.extents),
                min = DtoUtil.ToVector3Dto(combined.min),
                max = DtoUtil.ToVector3Dto(combined.max)
            };
        }

        public static object Raycast(Dictionary<string, object> parameters)
        {
            var originDto = ParamUtil.Vector3(parameters, "origin");
            var directionDto = ParamUtil.Vector3(parameters, "direction");
            var maxDistance = ParamUtil.Get(parameters, "maxDistance", 1000f);

            if (originDto == null || directionDto == null)
            {
                throw new System.ArgumentException("Both origin and direction must be provided as Vector3.");
            }

            var origin = new Vector3(originDto.x, originDto.y, originDto.z);
            var direction = new Vector3(directionDto.x, directionDto.y, directionDto.z).normalized;

            RaycastHit hit;
            if (Physics.Raycast(origin, direction, out hit, maxDistance))
            {
                return new
                {
                    hit = true,
                    distance = hit.distance,
                    point = DtoUtil.ToVector3Dto(hit.point),
                    normal = DtoUtil.ToVector3Dto(hit.normal),
                    colliderGameObject = hit.collider != null ? GameObjectPathUtil.GetPath(hit.collider.gameObject) : null
                };
            }

            return new
            {
                hit = false,
                distance = maxDistance
            };
        }
    }
}