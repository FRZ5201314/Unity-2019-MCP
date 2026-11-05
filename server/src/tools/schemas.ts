import { z } from "zod";

export const emptySchema = {};

// Unity instanceId 可能为负数，0 表示未提供。
const instanceIdSchema = z.number().int().refine(value => value !== 0, { message: "instanceId must not be 0" });

/** 对象寻址：path 与 instanceId 至少提供一个（由 Unity 侧校验）。 */
export const objectRefSchema = {
  path: z.string().min(1).optional(),
  instanceId: instanceIdSchema.optional(),
};

export const vector3Schema = z.object({
  x: z.number(),
  y: z.number(),
  z: z.number(),
});

export const colorSchema = z.object({
  r: z.number(),
  g: z.number(),
  b: z.number(),
  a: z.number().optional(),
});

export const hierarchyListSchema = {
  rootPath: z.string().optional(),
  rootInstanceId: instanceIdSchema.optional(),
  recursive: z.boolean().optional(),
  maxDepth: z.number().int().nonnegative().optional(),
  limit: z.number().int().positive().optional(),
};

export const gameObjectCreateSchema = {
  name: z.string().optional(),
  parentPath: z.string().optional(),
  parentInstanceId: instanceIdSchema.optional(),
  primitiveType: z.enum(["Cube", "Sphere", "Capsule", "Cylinder", "Plane", "Quad"]).optional(),
};

export const gameObjectRenameSchema = {
  path: z.string().min(1).optional(),
  instanceId: instanceIdSchema.optional(),
  name: z.string().min(1),
};

export const transformSetSchema = {
  path: z.string().min(1).optional(),
  instanceId: instanceIdSchema.optional(),
  position: vector3Schema.optional(),
  localPosition: vector3Schema.optional(),
  rotation: vector3Schema.optional(),
  localRotation: vector3Schema.optional(),
  scale: vector3Schema.optional(),
};

export const componentSchema = {
  path: z.string().min(1).optional(),
  instanceId: instanceIdSchema.optional(),
  typeName: z.string().min(1),
};

const propertyValueSchema = z.union([
  z.string(),
  z.number(),
  z.boolean(),
  z.null(),
  z.object({ x: z.number(), y: z.number() }),
  z.object({ x: z.number(), y: z.number(), z: z.number() }),
  z.object({ r: z.number(), g: z.number(), b: z.number(), a: z.number().optional() }),
]);

export const componentPropertyGetSchema = {
  path: z.string().min(1).optional(),
  instanceId: instanceIdSchema.optional(),
  typeName: z.string().min(1),
  propertyPath: z.string().min(1),
};

export const componentPropertySetSchema = {
  path: z.string().min(1).optional(),
  instanceId: instanceIdSchema.optional(),
  typeName: z.string().min(1),
  propertyPath: z.string().min(1),
  value: propertyValueSchema.optional(),
  objectReferenceAssetPath: z.string().optional(),
};

export const scriptCreateSchema = {
  assetPath: z.string().min(1),
  className: z.string().optional(),
  content: z.string().optional(),
  overwrite: z.boolean().optional(),
};

export const scriptAttachSchema = {
  path: z.string().min(1).optional(),
  instanceId: instanceIdSchema.optional(),
  typeName: z.string().min(1),
  compileTimeoutMs: z.number().int().positive().optional(),
};

export const sceneNewSchema = {
  setup: z.enum(["DefaultGameObjects", "EmptyScene"]).optional(),
  mode: z.enum(["Single", "Additive"]).optional(),
  discardUnsaved: z.boolean().optional(),
};

export const sceneOpenSchema = {
  path: z.string().min(1),
  mode: z.enum(["Single", "Additive"]).optional(),
  discardUnsaved: z.boolean().optional(),
};

export const sceneSaveAsSchema = {
  path: z.string().min(1),
  overwrite: z.boolean().optional(),
};

export const prefabCreateSchema = {
  path: z.string().min(1).optional(),
  instanceId: instanceIdSchema.optional(),
  assetPath: z.string().min(1),
  overwrite: z.boolean().optional(),
};

export const prefabInstantiateSchema = {
  assetPath: z.string().min(1),
  parentPath: z.string().optional(),
  parentInstanceId: instanceIdSchema.optional(),
};

export const assetFindSchema = {
  filter: z.string().min(1),
  folders: z.array(z.string().min(1)).optional(),
  offset: z.number().int().nonnegative().optional(),
  limit: z.number().int().positive().optional(),
};

export const assetPathSchema = {
  assetPath: z.string().min(1),
};

export const assetCreateFolderSchema = {
  parentPath: z.string().optional(),
  name: z.string().min(1),
};

export const bridgeSelectSchema = {
  url: z.string().min(1).optional(),
  projectPath: z.string().min(1).optional(),
  projectName: z.string().min(1).optional(),
  instanceId: z.string().min(1).optional(),
};

export const consoleGetLogsSchema = {
  types: z.array(z.string()).optional(),
  count: z.number().int().positive().optional(),
  clearAfterRead: z.boolean().optional(),
};

export const viewportScreenshotSchema = {
  target: z.enum(["SceneView", "GameView", "MainCamera"]).optional(),
  width: z.number().int().positive().optional(),
  height: z.number().int().positive().optional(),
  includeBase64: z.boolean().optional(),
};

export const editorPlayModeSchema = {
  action: z.enum(["play", "stop", "pause", "unpause", "step", "getState"]),
};

export const uiCreateSchema = {
  type: z.enum(["Canvas", "Button", "Text", "Image", "Panel"]),
  name: z.string().optional(),
  parentPath: z.string().optional(),
  parentInstanceId: instanceIdSchema.optional(),
  text: z.string().optional(),
};

export const physicsBoundsSchema = {
  path: z.string().min(1).optional(),
  instanceId: instanceIdSchema.optional(),
  includeInactive: z.boolean().optional(),
};

export const physicsRaycastSchema = {
  origin: vector3Schema,
  direction: vector3Schema,
  maxDistance: z.number().positive().optional(),
  layerMask: z.number().int().optional(),
  queryTriggers: z.boolean().optional(),
};

export const materialSetPropertySchema = {
  assetPath: z.string().optional(),
  path: z.string().optional(),
  instanceId: instanceIdSchema.optional(),
  materialIndex: z.number().int().nonnegative().optional(),
  color: colorSchema.optional(),
  colorProperty: z.string().optional(),
  floatProperties: z.record(z.number()).optional(),
  textureAssetPath: z.string().optional(),
  textureProperty: z.string().optional(),
};
