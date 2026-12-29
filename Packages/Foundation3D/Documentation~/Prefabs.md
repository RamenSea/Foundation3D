# Prefabs and pooled objects

- Make a prefab for each object that code creates or that is in more than one place. Give it one main component on the root.
- Declare a prefab field with the type of that component, not GameObject.
- For a part that several prefabs share, nest a prefab. For the same object with other values or art, make a prefab variant.
  Keep variants one level deep. If the object needs other components, make a new prefab and nest the shared parts.
- Put a change in the prefab. Use an override on an instance only for a value of that one instance, such as level setup.
  An overridden value ignores later changes to the prefab.
- In an Editor script, make a prefab with PrefabUtility.SaveAsPrefabAsset and edit it with PrefabUtility.EditPrefabContentsScope.
  Put it in a scene or in another prefab with PrefabUtility.InstantiatePrefab. To make a variant, save such an instance with SaveAsPrefabAsset.
- Game code must not write to a prefab. In the Editor, that changes the asset. Write to the instance.
- Inject and Awake run one time for a pooled object. OnEnable runs in each Get, before the caller sets a value.
  Reset state in OnEnable. Start work in a method that the caller calls after Get.
  Get resets the parent and the local position, rotation and scale to those of the prefab. Set yours after each Get.
