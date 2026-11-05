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
            var go = GameObjectPathUtil.ResolveRequired(parameters);
            var includeInactive = ParamUtil.Get(parameters, "includeInactive", false);
            var renderers = go.GetComponentsInChildren<Renderer>(includeInactive);
            var colliders = go.GetComponentsInChildren<Collider>(includeInactive);

            if (renderers.Length == 0 && colliders.Length == 0)
            {
                return new
                {
                    hasBounds = false,
                    path = GameObjectPathUtil.GetPath(go),
                    instanceId = go.GetInstanceID(),
                    position = DtoUtil.ToVector3Dto(go.transform.position)
                };
            }

            Bounds combined = new Bounds();
            var initialized = false;

            foreach (var renderer in renderers)
            {
                if (!initialized)
                {
                    combined = renderer.bounds;
                    initialized = true;
                }
                else
                {
                    combined.Encapsulate(renderer.bounds);
                }
            }

            foreach (var collider in colliders)
            {
                if (!initialized)
                {
                    combined = collider.bounds;
                    initialized = true;
                }
                else
                {
                    combined.Encapsulate(collider.bounds);
                }
            }

            return new
            {
                hasBounds = true,
                path = GameObjectPathUtil.GetPath(go),
                instanceId = go.GetInstanceID(),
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
            var layerMask = ParamUtil.Get(parameters, "layerMask", Physics.DefaultRaycastLayers);
            var queryTriggers = ParamUtil.Get(parameters, "queryTriggers", false);

            if (originDto == null || directionDto == null)
            {
                throw new System.ArgumentException("Both origin and direction must be provided as Vector3.");
            }

            var origin = new Vector3(originDto.x, originDto.y, originDto.z);
            var direction = new Vector3(directionDto.x, directionDto.y, directionDto.z).normalized;
            var triggerMode = queryTriggers ? QueryTriggerInteraction.Collide : QueryTriggerInteraction.Ignore;

            RaycastHit hit;
            if (Physics.Raycast(origin, direction, out hit, maxDistance, layerMask, triggerMode))
            {
                return new
                {
                    hit = true,
                    distance = hit.distance,
                    point = DtoUtil.ToVector3Dto(hit.point),
                    normal = DtoUtil.ToVector3Dto(hit.normal),
                    colliderGameObject = hit.collider != null ? GameObjectPathUtil.GetPath(hit.collider.gameObject) : null,
                    colliderInstanceId = hit.collider != null ? hit.collider.gameObject.GetInstanceID() : 0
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
