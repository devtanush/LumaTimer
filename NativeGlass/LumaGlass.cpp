#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <dwmapi.h>
#include <DispatcherQueue.h>
#include <d2d1effects.h>
#include <windows.graphics.effects.interop.h>
#include <windows.ui.composition.interop.h>
#include <winrt/Windows.Foundation.h>
#include <winrt/Windows.Foundation.Collections.h>
#include <winrt/Windows.Graphics.Effects.h>
#include <winrt/Windows.System.h>
#include <winrt/Windows.UI.Composition.h>
#include <winrt/Windows.UI.Composition.Desktop.h>
#include <memory>
#include <cwchar>
using namespace winrt;
using namespace Windows::Foundation;
using namespace Windows::Graphics::Effects;
using namespace Windows::UI::Composition;
using namespace Windows::UI::Composition::Desktop;
using ABI::Windows::Graphics::Effects::IGraphicsEffectD2D1Interop;
using ABI::Windows::Graphics::Effects::GRAPHICS_EFFECT_PROPERTY_MAPPING;
using ABI::Windows::Graphics::Effects::GRAPHICS_EFFECT_PROPERTY_MAPPING_DIRECT;

struct GaussianEffect : implements<GaussianEffect, IGraphicsEffect, IGraphicsEffectSource, IGraphicsEffectD2D1Interop>
{
    hstring m_name{L"Frost"};
    IGraphicsEffectSource m_source{nullptr};
    float m_amount{28.f};
    GaussianEffect(IGraphicsEffectSource const& source,float amount):m_source(source),m_amount(amount){}
    hstring Name() const { return m_name; }
    void Name(hstring const& name){m_name=name;}
    HRESULT STDMETHODCALLTYPE GetEffectId(GUID* id) noexcept override {
        if(!id)return E_POINTER;
        *id={0x1feb6d69,0x2fe6,0x4ac9,{0x8c,0x58,0x1d,0x7f,0x93,0xe7,0xa6,0xa5}};
        return S_OK;
    }
    HRESULT STDMETHODCALLTYPE GetNamedPropertyMapping(LPCWSTR name, UINT* index, GRAPHICS_EFFECT_PROPERTY_MAPPING* mapping) noexcept override {
        if(!name||!index||!mapping)return E_POINTER;
        if(wcscmp(name,L"BlurAmount")!=0)return E_INVALIDARG;
        *index=0;*mapping=GRAPHICS_EFFECT_PROPERTY_MAPPING_DIRECT;return S_OK;
    }
    HRESULT STDMETHODCALLTYPE GetPropertyCount(UINT* count) noexcept override {if(!count)return E_POINTER;*count=3;return S_OK;}
    HRESULT STDMETHODCALLTYPE GetProperty(UINT index, ABI::Windows::Foundation::IPropertyValue** value) noexcept override {
        if(!value)return E_POINTER;*value=nullptr;
        try{
            IPropertyValue p{nullptr};
            if(index==0)p=PropertyValue::CreateSingle(m_amount).as<IPropertyValue>();
            else if(index==1)p=PropertyValue::CreateUInt32(D2D1_GAUSSIANBLUR_OPTIMIZATION_QUALITY).as<IPropertyValue>();
            else if(index==2)p=PropertyValue::CreateUInt32(D2D1_BORDER_MODE_HARD).as<IPropertyValue>();
            else return E_INVALIDARG;
            *value=reinterpret_cast<ABI::Windows::Foundation::IPropertyValue*>(detach_abi(p));return S_OK;
        }catch(...){return to_hresult();}
    }
    HRESULT STDMETHODCALLTYPE GetSourceCount(UINT* count) noexcept override {if(!count)return E_POINTER;*count=1;return S_OK;}
    HRESULT STDMETHODCALLTYPE GetSource(UINT index,ABI::Windows::Graphics::Effects::IGraphicsEffectSource** value) noexcept override {
        if(!value)return E_POINTER;*value=nullptr;if(index!=0)return E_INVALIDARG;
        auto source=m_source;*value=reinterpret_cast<ABI::Windows::Graphics::Effects::IGraphicsEffectSource*>(detach_abi(source));return S_OK;
    }
};
struct GlassContext{
    Compositor compositor{nullptr};
    DesktopWindowTarget target{nullptr};
    ContainerVisual root{nullptr};
    SpriteVisual surface{nullptr};
    CompositionEffectBrush brush{nullptr};
};
// Process-lifetime queue: WPF owns and tears down the STA at exit. Avoid COM release after apartment shutdown.
static thread_local void* controller=nullptr;
static void EnsureQueue(){
    if(Windows::System::DispatcherQueue::GetForCurrentThread())return;
    DispatcherQueueOptions options{sizeof(DispatcherQueueOptions),DQTYPE_THREAD_CURRENT,DQTAT_COM_NONE};
    Windows::System::DispatcherQueueController queue{nullptr};
    check_hresult(CreateDispatcherQueueController(options,reinterpret_cast<ABI::Windows::System::IDispatcherQueueController**>(put_abi(queue))));controller=detach_abi(queue);
}
extern "C" __declspec(dllexport) HRESULT __stdcall LumaCreateGlass(HWND hwnd,float amount,void** result) noexcept {
    if(!result||!hwnd)return E_POINTER;*result=nullptr;
    try{
        EnsureQueue();
        BOOL enabled=TRUE;check_hresult(DwmSetWindowAttribute(hwnd,DWMWA_USE_HOSTBACKDROPBRUSH,&enabled,sizeof(enabled)));
        auto context=std::make_unique<GlassContext>();
        context->compositor=Compositor();
        auto interop=context->compositor.as<ABI::Windows::UI::Composition::Desktop::ICompositorDesktopInterop>();
        check_hresult(interop->CreateDesktopWindowTarget(hwnd,TRUE,reinterpret_cast<ABI::Windows::UI::Composition::Desktop::IDesktopWindowTarget**>(put_abi(context->target))));
        context->root=context->compositor.CreateContainerVisual();
        context->root.RelativeSizeAdjustment({1.f,1.f});
        context->target.Root(context->root);
        context->surface=context->compositor.CreateSpriteVisual();
        context->surface.RelativeSizeAdjustment({1.f,1.f});
        auto param=CompositionEffectSourceParameter(L"Backdrop");
        auto effect=make<GaussianEffect>(param,amount);
        auto factory=context->compositor.CreateEffectFactory(effect,single_threaded_vector<hstring>({L"Frost.BlurAmount"}));
        context->brush=factory.CreateBrush();
        context->brush.SetSourceParameter(L"Backdrop",context->compositor.CreateHostBackdropBrush());
        context->surface.Brush(context->brush);
        context->root.Children().InsertAtTop(context->surface);
        *result=context.release();return S_OK;
    }catch(...){return to_hresult();}
}
extern "C" __declspec(dllexport) HRESULT __stdcall LumaSetBlur(void* handle,float amount) noexcept{
    if(!handle)return E_POINTER;
    try {static_cast<GlassContext*>(handle)->brush.Properties().InsertScalar(L"Frost.BlurAmount",amount);return S_OK;}catch(...){return to_hresult();}
}
extern "C" __declspec(dllexport) void __stdcall LumaDestroyGlass(void* handle) noexcept{
    if(!handle)return;
    auto context=static_cast<GlassContext*>(handle);try{context->target.Root(nullptr);context->surface.Brush(nullptr);context->root.Children().RemoveAll();context->surface.Close();context->brush.Close();context->root.Close();context->target.Close();context->compositor.Close();}catch(...){}
    delete context;
}
