using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

using IKVM.Runtime;
using IKVM.Runtime.Accessors.Java.Io;

namespace IKVM.Java.Externs.java.io
{

    /// <summary>
    /// Implements the native methods for 'FileDescriptor'.
    /// </summary>
    static class FileDescriptor
    {

#if FIRST_PASS == false

        static FileDescriptorAccessor fileDescriptorAccessor;

        static FileDescriptorAccessor FileDescriptorAccessor => JVM.Internal.BaseAccessors.Get(ref fileDescriptorAccessor);

#endif

        /// <summary>
        /// Sets the underlying pointer object. Disposes any associated stream.
        /// </summary>
        /// <param name="self"></param>
        /// <param name="ptr"></param>
        static void SetPtr(object self, long ptr)
        {
#if FIRST_PASS
            throw new NotImplementedException();
#else
            lock (self)
            {
                var p = FileDescriptorAccessor.GetPtr(self);
                if (p != ptr || ptr == -1)
                {
                    var stream = (IDisposable)FileDescriptorAccessor.GetStream(self);
                    if (stream != null)
                    {
                        stream.Dispose();
                        FileDescriptorAccessor.SetStream(self, null);
                    }
                }

                FileDescriptorAccessor.SetPtr(self, ptr);
            }
#endif
        }

        /// <summary>
        /// Implements the native method 'getFd'.
        /// </summary>
        /// <param name="self"></param>
        /// <returns></returns>
        public static int getFd(object self)
        {
#if FIRST_PASS
            throw new NotImplementedException();
#else
            lock (self)
                return (int)FileDescriptorAccessor.GetPtr(self);
#endif
        }

        /// <summary>
        /// Implements the native method 'setFd'.
        /// </summary>
        /// <param name="self"></param>
        /// <param name="value"></param>
        public static void setFd(object self, int value)
        {
            SetPtr(self, value);
        }

        /// <summary>
        /// Implements the native method 'getHandle'.
        /// </summary>
        /// <param name="self"></param>
        /// <returns></returns>
        public static long getHandle(object self)
        {
#if FIRST_PASS
            throw new NotImplementedException();
#else
            lock (self)
                return FileDescriptorAccessor.GetPtr(self);
#endif
        }

        /// <summary>
        /// Maps a Java 11 standard descriptor to its Windows handle.
        /// </summary>
        public static long getHandle(int fd) => RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? GetWindowsStandardHandle(fd) : -1;

        /// <summary>
        /// Returns the append mode of a Java 11 standard descriptor on Unix.
        /// </summary>
        public static bool getAppend(int fd)
        {
#if FIRST_PASS
            throw new NotImplementedException();
#else
            return !RuntimeInformation.IsOSPlatform(OSPlatform.Windows) && LibIkvm.Instance.IsUnixFileAppend(fd);
#endif
        }

        /// <summary>
        /// Implements the native method 'setHandle'.
        /// </summary>
        /// <param name="self"></param>
        /// <param name="value"></param>
        public static void setHandle(object self, long value)
        {
            SetPtr(self, value);
        }

        /// <summary>
        /// Closes a Java 11 descriptor after clearing its native descriptor or managed stream.
        /// </summary>
        public static void close0(object self)
        {
#if FIRST_PASS
            throw new NotImplementedException();
#else
            lock (self)
            {
                var handle = FileDescriptorAccessor.GetPtr(self);
                var stream = FileDescriptorAccessor.GetStream(self);
                FileDescriptorAccessor.SetPtr(self, -1);
                if (stream != null)
                {
                    FileDescriptorAccessor.SetStream(self, null);
                    try
                    {
                        stream.Dispose();
                    }
                    catch (System.IO.IOException e)
                    {
                        throw new global::java.io.IOException(e.Message);
                    }
                }
                else if (handle != -1)
                {
                    var windows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
                    var closed = windows ? CloseHandle((IntPtr)handle) : LibIkvm.Instance.CloseUnixFile((int)handle) == 0;
                    if (!closed)
                    {
                        var error = Marshal.GetLastWin32Error();
                        // Failure to redirect a standard Unix stream leaves its descriptor open.
                        if (!windows && handle is >= 0 and <= 2)
                            FileDescriptorAccessor.SetPtr(self, handle);

                        throw new global::java.io.IOException(new Win32Exception(error).Message);
                    }
                }
            }
#endif
        }

        /// <summary>
        /// Implements the native method 'standardStream'.
        /// </summary>
        /// <param name="fd"></param>
        /// <returns></returns>
        public static object standardStream(int fd)
        {
#if FIRST_PASS
            throw new NotImplementedException();
#else
            var fdo = FileDescriptorAccessor.Init();
            FileDescriptorAccessor.SetPtr(fdo, GetStandardHandle(fd));
            return fdo;
#endif
        }

        [DllImport("Kernel32")]
        static extern IntPtr GetStdHandle(int nStdHandle);

        [DllImport("Kernel32", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool CloseHandle(IntPtr handle);

        /// <summary>
        /// Gets the standard handle for the given fd index.
        /// </summary>
        /// <param name="fd"></param>
        /// <returns></returns>
        static long GetStandardHandle(int fd)
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) && fd is >= 0 and <= 2)
                return GetWindowsStandardHandle(fd);

            return fd;
        }

        static long GetWindowsStandardHandle(int fd) => fd switch
        {
            0 => (long)GetStdHandle(-10),
            1 => (long)GetStdHandle(-11),
            2 => (long)GetStdHandle(-12),
            _ => -1,
        };

    }
}
