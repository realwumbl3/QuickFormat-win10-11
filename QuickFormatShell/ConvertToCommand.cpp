#include "ConvertToCommand.h"
#include "FormatEnum.h"
#include <new>
#include <string>
extern "C" const CLSID CLSID_ConvertToCommand = {
    0xe7b9a2c1, 0x4d5e, 0x4f6a, { 0x8b, 0x9c, 0x1d, 0x2e, 0x3f, 0x4a, 0x5b, 0x6c } };

ConvertToCommand::ConvertToCommand() = default;

ConvertToCommand::~ConvertToCommand()
{
    if (m_selection)
        m_selection->Release();
}

HRESULT ConvertToCommand::QueryInterface(REFIID riid, void** ppv)
{
    if (!ppv) return E_POINTER;
    *ppv = nullptr;
    if (riid == IID_IUnknown || riid == IID_IExplorerCommand)
    {
        *ppv = static_cast<IExplorerCommand*>(this);
        AddRef();
        return S_OK;
    }
    if (riid == IID_IObjectWithSelection)
    {
        *ppv = static_cast<IObjectWithSelection*>(this);
        AddRef();
        return S_OK;
    }
    return E_NOINTERFACE;
}

ULONG ConvertToCommand::AddRef()
{
    return (ULONG)InterlockedIncrement(&m_refCount);
}

ULONG ConvertToCommand::Release()
{
    ULONG n = (ULONG)InterlockedDecrement(&m_refCount);
    if (n == 0)
        delete this;
    return n;
}

HRESULT ConvertToCommand::SetSelection(IShellItemArray* psia)
{
    if (m_selection)
        m_selection->Release();
    m_selection = psia;
    if (m_selection)
        m_selection->AddRef();
    return S_OK;
}

HRESULT ConvertToCommand::GetSelection(REFIID riid, void** ppv)
{
    if (!m_selection)
        return E_FAIL;
    return m_selection->QueryInterface(riid, ppv);
}

HRESULT ConvertToCommand::GetTitle(IShellItemArray* /*psiItemArray*/, LPWSTR* ppszName)
{
    const wchar_t* title = L"Quick Format";
    size_t len = (wcslen(title) + 1) * sizeof(wchar_t);
    *ppszName = (LPWSTR)CoTaskMemAlloc(len);
    if (!*ppszName) return E_OUTOFMEMORY;
    wcscpy_s(*ppszName, len / sizeof(wchar_t), title);
    return S_OK;
}

HRESULT ConvertToCommand::GetIcon(IShellItemArray* /*psiItemArray*/, LPWSTR* ppszIcon)
{
    wchar_t dllPath[MAX_PATH] = {};
    HMODULE hMod = nullptr;
    static const int s_dllMarker = 0;
    if (!GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT,
        (LPCWSTR)&s_dllMarker, &hMod))
        return E_FAIL;
    if (GetModuleFileNameW(hMod, dllPath, MAX_PATH) == 0) return E_FAIL;

    std::wstring exePath = dllPath;
    size_t lastSlash = exePath.find_last_of(L"\\/");
    if (lastSlash != std::wstring::npos)
        exePath = exePath.substr(0, lastSlash + 1) + L"QuickFormat.exe";
    else
        exePath = L"QuickFormat.exe";

    std::wstring iconPath = exePath + L",0";
    size_t charCount = iconPath.size() + 1;
    size_t byteCount = charCount * sizeof(wchar_t);
    *ppszIcon = (LPWSTR)CoTaskMemAlloc(byteCount);
    if (!*ppszIcon) return E_OUTOFMEMORY;
    wcscpy_s(*ppszIcon, charCount, iconPath.c_str());

    return S_OK;
}

HRESULT ConvertToCommand::GetToolTip(IShellItemArray* /*psiItemArray*/, LPWSTR* /*ppszInfotip*/)
{
    return E_NOTIMPL;
}

HRESULT ConvertToCommand::GetCanonicalName(GUID* pguidCommandName)
{
    *pguidCommandName = CLSID_ConvertToCommand;
    return S_OK;
}

HRESULT ConvertToCommand::GetState(IShellItemArray* /*psiItemArray*/, BOOL /*fOkToBeSlow*/, EXPCMDSTATE* pdwFlags)
{
    *pdwFlags = ECS_ENABLED;
    return S_OK;
}

HRESULT ConvertToCommand::Invoke(IShellItemArray* /*psiItemArray*/, IBindCtx* /*pbc*/)
{
    return S_OK; // Root item; subcommands do the work
}

HRESULT ConvertToCommand::GetFlags(EXPCMDFLAGS* pFlags)
{
    *pFlags = ECF_HASSUBCOMMANDS;
    return S_OK;
}

HRESULT ConvertToCommand::EnumSubCommands(IEnumExplorerCommand** ppEnum)
{
    *ppEnum = new (std::nothrow) FormatEnum(this);
    if (!*ppEnum) return E_OUTOFMEMORY;
    (*ppEnum)->AddRef();
    return S_OK;
}

// Class factory
HRESULT ConvertToCommandFactory::QueryInterface(REFIID riid, void** ppv)
{
    if (riid == IID_IUnknown || riid == IID_IClassFactory)
    {
        *ppv = static_cast<IClassFactory*>(this);
        AddRef();
        return S_OK;
    }
    *ppv = nullptr;
    return E_NOINTERFACE;
}

ULONG ConvertToCommandFactory::AddRef() { return (ULONG)InterlockedIncrement(&m_refCount); }
ULONG ConvertToCommandFactory::Release()
{
    ULONG n = (ULONG)InterlockedDecrement(&m_refCount);
    if (n == 0) delete this;
    return n;
}

HRESULT ConvertToCommandFactory::CreateInstance(IUnknown* pUnkOuter, REFIID riid, void** ppv)
{
    if (pUnkOuter) return CLASS_E_NOAGGREGATION;
    ConvertToCommand* p = new (std::nothrow) ConvertToCommand();
    if (!p) return E_OUTOFMEMORY;
    HRESULT hr = p->QueryInterface(riid, ppv);
    p->Release();
    return hr;
}

HRESULT ConvertToCommandFactory::LockServer(BOOL fLock)
{
    if (fLock) IncrementLockCount(); else DecrementLockCount();
    return S_OK;
}

extern "C" HRESULT __stdcall DllGetClassObject(REFCLSID rclsid, REFIID riid, LPVOID* ppv)
{
    if (rclsid != CLSID_ConvertToCommand)
        return CLASS_E_CLASSNOTAVAILABLE;
    ConvertToCommandFactory* f = new (std::nothrow) ConvertToCommandFactory();
    if (!f) return E_OUTOFMEMORY;
    HRESULT hr = f->QueryInterface(riid, ppv);
    f->Release();
    return hr;
}
