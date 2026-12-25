"use client";

import { catchError } from "next/error";

// The header is on every page, so a control that fails leaves its own place empty instead of taking the page with it.
export const HeaderControlBoundary = catchError(() => null);
