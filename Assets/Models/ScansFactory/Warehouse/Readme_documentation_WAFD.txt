Thank you for supporting our work!

This project could get 8x higher textures from here: https://bit.ly/3Amfrhe

You need to replace the textures from the Assets\ScansFactory\Warehouse\Common\Textures

All rendering pipelines are in folders:

HDRP
Assets\ScansFactory\Warehouse\HDRP

URP
Assets\ScansFactory\Warehouse\URP

Builtin
Assets\ScansFactory\Warehouse\BuiltIn

If the entire scene is pink, check if the correct rendering pipeline is installed in the project.
Also, make sure to set the correct rendering pipeline asset in both the Quality settings and the Graphics settings.
They can be found in the following folders:

HDRP
Assets\ScansFactory\Warehouse\HDRP\Demo\HDRPSettings\Warehouse_HDRP_Asset.asset

URP
Assets\ScansFactory\Warehouse\URP\Demo\URP_Settings\URP-Balanced.asset

Builtin:
To use our post-processing in the Built-in Render Pipeline, you need to download the Post Processing package from the Package Manager.
Folder for attaching post-processing:
Assets\ScansFactory\Warehouse\BuiltIn\Demo\Warehouse_01_BuiltIn_Profiles\BuiltIn.asset
To ensure the Built-in settings work correctly, we recommend starting a clean project with Unity's default Built-in settings.
Remember to add the “PostProcessing” layer in Layers, in slot 6.

If the tips of the plants or water appear silver, reduce the Intensity Multiplier under Lighting ? Environment ? Environment Reflections to 0.2

If shadows are not visible in Built-in, please set the Shadow Distance to 150 in Project Settings.

If everything works well and you’d like to support us, please consider leaving a review — it really helps us continue creating more content for you!

For any questions or issues, feel free to contact us at support@scansfactory.com.
— Scans Factory Team