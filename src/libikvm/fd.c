#if defined(LINUX) || defined(MACOSX)

#include <errno.h>
#include <fcntl.h>
#include <unistd.h>

__attribute__((visibility("default")))
int IKVM_fd_is_append(int fd)
{
    int flags = fcntl(fd, F_GETFL);
    return flags >= 0 && (flags & O_APPEND) != 0;
}

__attribute__((visibility("default")))
int IKVM_fd_close(int fd)
{
    if (fd < STDIN_FILENO || fd > STDERR_FILENO)
        return close(fd);

    // Keep the standard descriptor reserved so a later open cannot reuse it.
    int replacement = open("/dev/null", O_WRONLY);
    if (replacement < 0)
        return -1;
    if (replacement == fd)
        return 0;

    int result = dup2(replacement, fd);
    int saved_error = errno;
    close(replacement);
    errno = saved_error;
    return result < 0 ? -1 : 0;
}

#endif
