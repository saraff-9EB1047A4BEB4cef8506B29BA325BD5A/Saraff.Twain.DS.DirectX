/*  This file is part of the Saraff DirectX DS.
 *
 *  This file is intentionally built for both net48 and net8.0-windows.
 *  Keep DataSource/IoC bindings outside AssemblyInfo.cs so they are not
 *  removed by the #if !NETCOREAPP guard around legacy assembly metadata.
 */
using System.Runtime.CompilerServices;
using Saraff.Twain.DS;
using Saraff.Twain.DS.DirectX;
using Saraff.Twain.DS.DirectX.ComponentModel;
using Saraff.Twain.DS.DirectX.FileSystem;
using Extensions = Saraff.Twain.DS.Extensions;
using IoC = Saraff.Twain.DS.IoC;

[assembly: InternalsVisibleTo("Saraff.Twain.DS.DirectX.Tests")]
[assembly: DataSource(typeof(MediaDataSource), MaxConnectionCount = 1)]
[assembly: IoC.BindService(typeof(Extensions.ILog), typeof(Saraff.Twain.DS.DirectX.Core._LogService))]
[assembly: IoC.BindService(typeof(IVideoDevices), typeof(Saraff.Twain.DS.DirectX.Core._VideoDevices))]
[assembly: IoC.BindService(typeof(IAcquiredImages), typeof(Saraff.Twain.DS.DirectX.Core._AcquiredImages))]
[assembly: IoC.BindService(typeof(IPersistent), typeof(Saraff.Twain.DS.DirectX.Core._PersistentService))]
[assembly: IoC.BindService(typeof(ICameraCatalog), typeof(VideoDeviceCatalog))]
[assembly: IoC.BindService(typeof(ICameraFileSystem), typeof(CameraFileSystem))]
