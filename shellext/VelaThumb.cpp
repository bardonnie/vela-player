// 资源管理器缩略图扩展。自身不解码：启动同目录的 Vela.exe --thumbnail 取帧，再转成位图。
// 注册表项由 Vela.exe --register 写入（src/Vela/Platform/Shell.cs），CLSID 必须一致。
#define UNICODE
#define _UNICODE
#include <windows.h>
#include <shlwapi.h>
#include <thumbcache.h>
#include <new>
#include <string>

// {ADE2D3D5-C8FA-41C1-B152-35105F2A48D3}
static const CLSID kClsid = {0xade2d3d5, 0xc8fa, 0x41c1, {0xb1, 0x52, 0x35, 0x10, 0x5f, 0x2a, 0x48, 0xd3}};
static const DWORD kMagic = 0x31485456; // 'VTH1'
static const DWORD kTimeoutMs = 15000;
static HMODULE g_module;
static LONG g_refs;

static bool ReadAll(HANDLE f, void* p, DWORD n)
{
    DWORD got = 0;
    return ReadFile(f, p, n, &got, nullptr) && got == n;
}

static HBITMAP LoadFrame(const wchar_t* path)
{
    HANDLE f = CreateFileW(path, GENERIC_READ, FILE_SHARE_READ, nullptr, OPEN_EXISTING, 0, nullptr);
    if (f == INVALID_HANDLE_VALUE) return nullptr;
    HBITMAP bmp = nullptr;
    struct { DWORD magic; LONG w, h; } head;
    if (ReadAll(f, &head, sizeof head) && head.magic == kMagic && head.w > 0 && head.h > 0 && head.w <= 4096 && head.h <= 4096)
    {
        BITMAPINFO bi = {};
        bi.bmiHeader.biSize = sizeof bi.bmiHeader;
        bi.bmiHeader.biWidth = head.w;
        bi.bmiHeader.biHeight = -head.h; // 自上而下
        bi.bmiHeader.biPlanes = 1;
        bi.bmiHeader.biBitCount = 32;
        bi.bmiHeader.biCompression = BI_RGB;
        void* bits = nullptr;
        bmp = CreateDIBSection(nullptr, &bi, DIB_RGB_COLORS, &bits, nullptr, 0);
        if (bmp && !ReadAll(f, bits, (DWORD)head.w * (DWORD)head.h * 4)) { DeleteObject(bmp); bmp = nullptr; }
    }
    CloseHandle(f);
    return bmp;
}

static std::wstring ExePath()
{
    std::wstring s(32768, L'\0');
    DWORD n = GetModuleFileNameW(g_module, &s[0], (DWORD)s.size());
    s.resize(n);
    size_t slash = s.find_last_of(L'\\');
    return slash == std::wstring::npos ? std::wstring() : s.substr(0, slash + 1) + L"Vela.exe";
}

static HRESULT Grab(const std::wstring& file, UINT size, HBITMAP* out)
{
    // 网盘的“仅联机”文件：不要为了缩略图把整个文件下载下来
    DWORD attr = GetFileAttributesW(file.c_str());
    if (attr == INVALID_FILE_ATTRIBUTES || (attr & (FILE_ATTRIBUTE_OFFLINE | 0x00400000 /* RECALL_ON_DATA_ACCESS */ | 0x00040000 /* RECALL_ON_OPEN */)))
        return E_FAIL;
    std::wstring exe = ExePath();
    wchar_t dir[MAX_PATH + 1], tmp[MAX_PATH + 1];
    if (exe.empty() || !GetTempPathW(MAX_PATH, dir) || !GetTempFileNameW(dir, L"vth", 0, tmp)) return E_FAIL;

    // Windows 文件名不能含引号，直接加引号即可
    std::wstring cmd = L"\"" + exe + L"\" --thumbnail " + std::to_wstring(size) + L" \"" + tmp + L"\" \"" + file + L"\"";
    STARTUPINFOW si = {};
    si.cb = sizeof si;
    si.dwFlags = STARTF_FORCEOFFFEEDBACK;
    PROCESS_INFORMATION pi = {};
    HRESULT hr = E_FAIL;
    if (CreateProcessW(exe.c_str(), &cmd[0], nullptr, nullptr, FALSE, CREATE_NO_WINDOW | BELOW_NORMAL_PRIORITY_CLASS, nullptr, nullptr, &si, &pi))
    {
        DWORD code = 1;
        if (WaitForSingleObject(pi.hProcess, kTimeoutMs) != WAIT_OBJECT_0)
        {
            TerminateProcess(pi.hProcess, 1);
            WaitForSingleObject(pi.hProcess, 1000);
        }
        else if (GetExitCodeProcess(pi.hProcess, &code) && code == 0 && (*out = LoadFrame(tmp)))
            hr = S_OK;
        CloseHandle(pi.hThread);
        CloseHandle(pi.hProcess);
    }
    DeleteFileW(tmp);
    return hr;
}

class Provider final : public IInitializeWithFile, public IThumbnailProvider
{
    LONG refs_ = 1;
    std::wstring file_;
    ~Provider() { InterlockedDecrement(&g_refs); }

public:
    Provider() { InterlockedIncrement(&g_refs); }

    STDMETHODIMP QueryInterface(REFIID iid, void** out) override
    {
        if (!out) return E_POINTER;
        if (iid == IID_IUnknown || iid == __uuidof(IInitializeWithFile)) *out = static_cast<IInitializeWithFile*>(this);
        else if (iid == __uuidof(IThumbnailProvider)) *out = static_cast<IThumbnailProvider*>(this);
        else { *out = nullptr; return E_NOINTERFACE; }
        AddRef();
        return S_OK;
    }
    STDMETHODIMP_(ULONG) AddRef() override { return InterlockedIncrement(&refs_); }
    STDMETHODIMP_(ULONG) Release() override
    {
        LONG n = InterlockedDecrement(&refs_);
        if (!n) delete this;
        return n;
    }
    STDMETHODIMP Initialize(LPCWSTR path, DWORD) override
    {
        if (!path) return E_POINTER;
        if (!file_.empty()) return HRESULT_FROM_WIN32(ERROR_ALREADY_INITIALIZED);
        try { file_ = path; } catch (...) { return E_OUTOFMEMORY; }
        return S_OK;
    }
    STDMETHODIMP GetThumbnail(UINT cx, HBITMAP* bmp, WTS_ALPHATYPE* alpha) override
    {
        if (!bmp || !alpha) return E_POINTER;
        *bmp = nullptr;
        *alpha = WTSAT_RGB;
        if (file_.empty()) return E_UNEXPECTED;
        try { return Grab(file_, cx, bmp); } catch (...) { return E_OUTOFMEMORY; }
    }
};

class Factory final : public IClassFactory
{
    LONG refs_ = 1;
    ~Factory() { InterlockedDecrement(&g_refs); }

public:
    Factory() { InterlockedIncrement(&g_refs); }

    STDMETHODIMP QueryInterface(REFIID iid, void** out) override
    {
        if (!out) return E_POINTER;
        if (iid != IID_IUnknown && iid != IID_IClassFactory) { *out = nullptr; return E_NOINTERFACE; }
        *out = static_cast<IClassFactory*>(this);
        AddRef();
        return S_OK;
    }
    STDMETHODIMP_(ULONG) AddRef() override { return InterlockedIncrement(&refs_); }
    STDMETHODIMP_(ULONG) Release() override
    {
        LONG n = InterlockedDecrement(&refs_);
        if (!n) delete this;
        return n;
    }
    STDMETHODIMP CreateInstance(IUnknown* outer, REFIID iid, void** out) override
    {
        if (!out) return E_POINTER;
        *out = nullptr;
        if (outer) return CLASS_E_NOAGGREGATION;
        Provider* p = new (std::nothrow) Provider;
        if (!p) return E_OUTOFMEMORY;
        HRESULT hr = p->QueryInterface(iid, out);
        p->Release();
        return hr;
    }
    STDMETHODIMP LockServer(BOOL lock) override
    {
        if (lock) InterlockedIncrement(&g_refs); else InterlockedDecrement(&g_refs);
        return S_OK;
    }
};

STDAPI DllGetClassObject(REFCLSID clsid, REFIID iid, void** out)
{
    if (!out) return E_POINTER;
    *out = nullptr;
    if (clsid != kClsid) return CLASS_E_CLASSNOTAVAILABLE;
    Factory* f = new (std::nothrow) Factory;
    if (!f) return E_OUTOFMEMORY;
    HRESULT hr = f->QueryInterface(iid, out);
    f->Release();
    return hr;
}

STDAPI DllCanUnloadNow() { return g_refs ? S_FALSE : S_OK; }

BOOL WINAPI DllMain(HINSTANCE h, DWORD why, LPVOID)
{
    if (why == DLL_PROCESS_ATTACH) { g_module = h; DisableThreadLibraryCalls(h); }
    return TRUE;
}
