using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace CodexOpening
{
    // 只读取设备总音量；修复操作仅限当前启动器自己的音频会话。
    public static class AudioSessionControl
    {
        public sealed class Snapshot
        {
            public bool DeviceMuted, SessionFound, SessionMuted, Repaired;
            public float DeviceVolume, DevicePeak, SessionVolume, SessionPeak;
            public string Error;
        }
        [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] private class Enumerator { }
        [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] private interface IDevices
        {
            [PreserveSig] int Enumerate(int flow,uint mask,out IntPtr devices);
            [PreserveSig] int Default(int flow,int role,out IDevice device);
        }
        [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] private interface IDevice
        { [PreserveSig] int Activate(ref Guid iid,uint context,IntPtr activation,[MarshalAs(UnmanagedType.IUnknown)] out object value); }
        [ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] private interface IManager
        {
            [PreserveSig] int Control(ref Guid session,uint flags,out IntPtr control);
            [PreserveSig] int Volume(ref Guid session,uint flags,out IntPtr volume);
            [PreserveSig] int Sessions(out ISessions sessions);
        }
        [ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] private interface ISessions
        { [PreserveSig] int Count(out int count); [PreserveSig] int Session(int index,out ISession session); }
        [ComImport,Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] private interface ISession
        {
            [PreserveSig] int State(out int state);
            [PreserveSig] int DisplayName(out IntPtr name);
            [PreserveSig] int SetName(IntPtr name,IntPtr context);
            [PreserveSig] int Icon(out IntPtr path);
            [PreserveSig] int SetIcon(IntPtr path,IntPtr context);
            [PreserveSig] int Group(out Guid group);
            [PreserveSig] int SetGroup(ref Guid group,IntPtr context);
            [PreserveSig] int Register(IntPtr callback);
            [PreserveSig] int Unregister(IntPtr callback);
            [PreserveSig] int Identifier(out IntPtr id);
            [PreserveSig] int Instance(out IntPtr id);
            [PreserveSig] int Process(out uint process);
        }
        [ComImport,Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] private interface IVolume
        {
            [PreserveSig] int SetVolume(float level,ref Guid context);
            [PreserveSig] int GetVolume(out float level);
            [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute,ref Guid context);
            [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
        }
        [ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] private interface IEndpoint
        {
            int Register(IntPtr callback); int Unregister(IntPtr callback); int Channels(out uint count);
            int SetDb(float level,ref Guid context); int SetScalar(float level,ref Guid context);
            int GetDb(out float level); int GetScalar(out float level);
            int SetChannelDb(uint channel,float level,ref Guid context); int SetChannelScalar(uint channel,float level,ref Guid context);
            int GetChannelDb(uint channel,out float level); int GetChannelScalar(uint channel,out float level);
            int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute,ref Guid context); int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
        }
        [ComImport,Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] private interface IMeter
        { [PreserveSig] int Peak(out float peak); }
        private static void Release(object value) { if(value!=null&&Marshal.IsComObject(value))Marshal.ReleaseComObject(value); }
        public static Snapshot Inspect(int processId,bool repairOwnSession)
        { return InspectAsync(processId,repairOwnSession).Result; }
        public static Task<Snapshot> InspectAsync(int processId,bool repairOwnSession)
        {
            if(repairOwnSession&&processId!=Process.GetCurrentProcess().Id)throw new InvalidOperationException("仅允许修复当前进程的音频会话。");
            return Task.Run(delegate { return Read(processId,repairOwnSession); });
        }
        private static Snapshot Read(int processId,bool repair)
        {
            var result=new Snapshot();object enumerator=null,endpoint=null,manager=null;IDevice device=null;ISessions sessions=null;
            try
            {
                enumerator=new Enumerator();Marshal.ThrowExceptionForHR(((IDevices)enumerator).Default(0,1,out device));
                Guid endpointId=typeof(IEndpoint).GUID;Marshal.ThrowExceptionForHR(device.Activate(ref endpointId,23,IntPtr.Zero,out endpoint));
                ((IEndpoint)endpoint).GetScalar(out result.DeviceVolume);((IEndpoint)endpoint).GetMute(out result.DeviceMuted);
                object meter=null;try{Guid meterId=typeof(IMeter).GUID;device.Activate(ref meterId,23,IntPtr.Zero,out meter);if(meter!=null)((IMeter)meter).Peak(out result.DevicePeak);}finally{Release(meter);}
                Guid managerId=typeof(IManager).GUID;Marshal.ThrowExceptionForHR(device.Activate(ref managerId,23,IntPtr.Zero,out manager));
                Marshal.ThrowExceptionForHR(((IManager)manager).Sessions(out sessions));int count;sessions.Count(out count);
                for(int i=0;i<count;i++)
                {
                    ISession session=null;
                    try
                    {
                        sessions.Session(i,out session);uint pid;session.Process(out pid);if(pid!=(uint)processId)continue;
                        result.SessionFound=true;var volume=(IVolume)session;bool muted;float level;volume.GetMute(out muted);volume.GetVolume(out level);
                        result.SessionMuted|=muted;result.SessionVolume=Math.Max(result.SessionVolume,level);
                        if(repair&&(muted||level<.01f)){Guid context=Guid.Empty;volume.SetMute(false,ref context);volume.SetVolume(1,ref context);result.Repaired=true;}
                        try{float peak;((IMeter)session).Peak(out peak);result.SessionPeak=Math.Max(result.SessionPeak,peak);}catch(InvalidCastException){}
                    }
                    finally{Release(session);}
                }
            }
            catch(Exception e){result.Error=e.GetType().Name+": "+e.Message;}
            finally{Release(sessions);Release(manager);Release(endpoint);Release(device);Release(enumerator);}
            return result;
        }
    }
}
