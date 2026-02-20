#include "FormatEnum.h"
#include "ConvertToCommand.h"
#include "ConvertToFormatCommand.h"
#include <new>

const FormatEnum::FormatInfo FormatEnum::s_formats[6] = {
    { L"PNG",  L"png" },
    { L"JPEG", L"jpeg" },
    { L"WebP", L"webp" },
    { L"BMP",  L"bmp" },
    { L"GIF",  L"gif" },
    { L"TIFF", L"tiff" },
};

FormatEnum::FormatEnum(ConvertToCommand* parent) : m_parent(parent)
{
    if (m_parent) m_parent->AddRef();
}

FormatEnum::~FormatEnum()
{
    if (m_parent) m_parent->Release();
}

HRESULT FormatEnum::QueryInterface(REFIID riid, void** ppv)
{
    if (riid == IID_IUnknown || riid == IID_IEnumExplorerCommand)
    {
        *ppv = static_cast<IEnumExplorerCommand*>(this);
        AddRef();
        return S_OK;
    }
    *ppv = nullptr;
    return E_NOINTERFACE;
}

ULONG FormatEnum::AddRef() { return (ULONG)InterlockedIncrement(&m_refCount); }
ULONG FormatEnum::Release()
{
    ULONG n = (ULONG)InterlockedDecrement(&m_refCount);
    if (n == 0) delete this;
    return n;
}

HRESULT FormatEnum::Next(ULONG celt, IExplorerCommand** pCommands, ULONG* pceltFetched)
{
    if (!pCommands) return E_POINTER;
    ULONG fetched = 0;
    while (fetched < celt && m_index < 6)
    {
        pCommands[fetched] = new (std::nothrow) ConvertToFormatCommand(m_parent,
            s_formats[m_index].name, s_formats[m_index].arg);
        if (!pCommands[fetched]) return E_OUTOFMEMORY;
        pCommands[fetched]->AddRef();
        fetched++;
        m_index++;
    }
    if (pceltFetched) *pceltFetched = fetched;
    return (fetched == celt) ? S_OK : S_FALSE;
}

HRESULT FormatEnum::Skip(ULONG celt)
{
    ULONG sum = m_index + celt;
    m_index = (sum > 6) ? 6u : sum;
    return S_OK;
}

HRESULT FormatEnum::Reset() { m_index = 0; return S_OK; }

HRESULT FormatEnum::Clone(IEnumExplorerCommand** ppEnum)
{
    if (!ppEnum) return E_POINTER;
    *ppEnum = new (std::nothrow) FormatEnum(m_parent);
    if (!*ppEnum) return E_OUTOFMEMORY;
    ((FormatEnum*)*ppEnum)->m_index = m_index;
    (*ppEnum)->AddRef();
    return S_OK;
}
