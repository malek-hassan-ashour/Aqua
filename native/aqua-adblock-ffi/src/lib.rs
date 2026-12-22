//! Minimal C-ABI bridge exposing `brave/adblock-rust` (`adblock::Engine`) to C# / .NET.
//!
//! No ad-blocking rule parsing or matching logic is reimplemented here.
//! All rule compilation, network matching, and cosmetic resource lookup are
//! delegated directly to the official `adblock` crate (MPL-2.0).
//!
//! Every entry point is panic-safe: a panic inside the crate is caught and
//! reported as `AQUA_ERR_PANIC` instead of unwinding into the .NET runtime.

use std::ffi::{CStr, CString};
use std::os::raw::{c_char, c_int};
use std::panic::{catch_unwind, AssertUnwindSafe};
use std::ptr;

use adblock::lists::{FilterSet, ParseOptions};
use adblock::request::Request;
use adblock::Engine;

pub const AQUA_OK: c_int = 0;
pub const AQUA_ERR_NULL_ARG: c_int = 1;
pub const AQUA_ERR_INVALID_UTF8: c_int = 2;
pub const AQUA_ERR_REQUEST_PARSE: c_int = 3;
pub const AQUA_ERR_PANIC: c_int = 4;

/// Opaque handle owned by the C# caller; release with `aqua_adblock_destroy`.
pub struct AquaAdblockHandle {
    engine: Engine,
}

/// Result structure returned by `aqua_adblock_check_network`.
#[repr(C)]
pub struct AquaNetworkCheckResult {
    /// Non-zero if the request should be blocked.
    pub matched: c_int,
    /// Non-zero if an `important` rule matched (exceptions do not apply).
    pub important: c_int,
    /// Optional allocated UTF-8 redirect body; free with `aqua_adblock_free_string`.
    pub redirect: *mut c_char,
}

unsafe fn read_c_str<'a>(ptr: *const c_char) -> Result<&'a str, c_int> {
    if ptr.is_null() {
        return Err(AQUA_ERR_NULL_ARG);
    }
    CStr::from_ptr(ptr)
        .to_str()
        .map_err(|_| AQUA_ERR_INVALID_UTF8)
}

/// Creates a new Brave Adblock engine instance from raw filter-list text
/// (Aqua's built-in list, EasyList, EasyPrivacy, threat lists).
///
/// Safety:
/// - `rules_utf8` must be a valid null-terminated UTF-8 string.
/// - The returned pointer must be released with `aqua_adblock_destroy`.
#[no_mangle]
pub unsafe extern "C" fn aqua_adblock_create(
    rules_utf8: *const c_char,
    out_handle: *mut *mut AquaAdblockHandle,
) -> c_int {
    if out_handle.is_null() {
        return AQUA_ERR_NULL_ARG;
    }
    *out_handle = ptr::null_mut();

    let result = catch_unwind(AssertUnwindSafe(|| {
        let rules_text = match read_c_str(rules_utf8) {
            Ok(s) => s,
            Err(code) => return code,
        };

        let mut filter_set = FilterSet::new(false);
        filter_set.add_filter_list(rules_text.to_string(), ParseOptions::default());

        let engine = Engine::new_with_filter_set(filter_set);
        let handle = Box::new(AquaAdblockHandle { engine });
        *out_handle = Box::into_raw(handle);
        AQUA_OK
    }));

    result.unwrap_or(AQUA_ERR_PANIC)
}

/// Evaluates a single network request against the Brave Adblock engine.
///
/// Safety:
/// - `handle` must come from `aqua_adblock_create`.
/// - All string arguments must be valid null-terminated UTF-8 strings.
/// - If `out_result.redirect` is non-null, free it via `aqua_adblock_free_string`.
#[no_mangle]
pub unsafe extern "C" fn aqua_adblock_check_network(
    handle: *const AquaAdblockHandle,
    url_utf8: *const c_char,
    source_url_utf8: *const c_char,
    request_type_utf8: *const c_char,
    out_result: *mut AquaNetworkCheckResult,
) -> c_int {
    if handle.is_null() || out_result.is_null() {
        return AQUA_ERR_NULL_ARG;
    }
    *out_result = AquaNetworkCheckResult {
        matched: 0,
        important: 0,
        redirect: ptr::null_mut(),
    };

    let result = catch_unwind(AssertUnwindSafe(|| {
        let url = match read_c_str(url_utf8) {
            Ok(s) => s,
            Err(code) => return code,
        };
        let source_url = match read_c_str(source_url_utf8) {
            Ok(s) => s,
            Err(code) => return code,
        };
        let request_type = match read_c_str(request_type_utf8) {
            Ok(s) => s,
            Err(code) => return code,
        };

        let request = match Request::new(url, source_url, request_type, "GET") {
            Ok(r) => r,
            Err(_) => return AQUA_ERR_REQUEST_PARSE,
        };

        let blocker_result = (*handle).engine.check_network_request(&request);
        let blocked = blocker_result.should_block();
        let important = blocker_result.important;
        let redirect_ptr = match blocker_result.redirect {
            Some(r) => CString::new(r).map(|c| c.into_raw()).unwrap_or(ptr::null_mut()),
            None => ptr::null_mut(),
        };

        *out_result = AquaNetworkCheckResult {
            matched: if blocked { 1 } else { 0 },
            important: if important { 1 } else { 0 },
            redirect: redirect_ptr,
        };

        AQUA_OK
    }));

    result.unwrap_or(AQUA_ERR_PANIC)
}

/// Returns JSON cosmetic hiding selectors and scriptlets for the given page URL.
///
/// Safety:
/// - `out_json` receives a heap-allocated UTF-8 string; free it with `aqua_adblock_free_string`.
#[no_mangle]
pub unsafe extern "C" fn aqua_adblock_cosmetic_resources(
    handle: *const AquaAdblockHandle,
    url_utf8: *const c_char,
    out_json: *mut *mut c_char,
) -> c_int {
    if handle.is_null() || out_json.is_null() {
        return AQUA_ERR_NULL_ARG;
    }
    *out_json = ptr::null_mut();

    let result = catch_unwind(AssertUnwindSafe(|| {
        let url = match read_c_str(url_utf8) {
            Ok(s) => s,
            Err(code) => return code,
        };

        let resources = (*handle).engine.url_cosmetic_resources(url);

        // Sorted so the payload is stable across runs (HashSet iteration order is not).
        let mut hide_selectors: Vec<&String> = resources.hide_selectors.iter().collect();
        hide_selectors.sort();
        let mut procedural_actions: Vec<&String> = resources.procedural_actions.iter().collect();
        procedural_actions.sort();

        let payload = serde_json::json!({
            "hide_selectors": hide_selectors,
            "procedural_actions": procedural_actions,
            "injected_script": resources.injected_script,
            "generichide": resources.generichide
        });

        let json = payload.to_string();
        match CString::new(json) {
            Ok(cstr) => {
                *out_json = cstr.into_raw();
                AQUA_OK
            }
            Err(_) => AQUA_ERR_INVALID_UTF8,
        }
    }));

    result.unwrap_or(AQUA_ERR_PANIC)
}

/// Frees a UTF-8 string allocated by this library.
#[no_mangle]
pub unsafe extern "C" fn aqua_adblock_free_string(ptr: *mut c_char) {
    if !ptr.is_null() {
        drop(CString::from_raw(ptr));
    }
}

/// Destroys an engine handle created by `aqua_adblock_create`.
#[no_mangle]
pub unsafe extern "C" fn aqua_adblock_destroy(handle: *mut AquaAdblockHandle) {
    if !handle.is_null() {
        drop(Box::from_raw(handle));
    }
}
