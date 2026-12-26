import { getOwnProfile } from "../server/queries";

export interface OwnRecord {
  readonly id: string;
  readonly name: string;
}

// The record of the person who is signed in, for a form of another module that fills them in; undefined when they have none
// or it cannot be read, and the form then asks for somebody.
export async function readOwnRecord(): Promise<OwnRecord | undefined> {
  const read = await getOwnProfile();
  if (read.status !== "read" || !read.profile.id || !read.profile.displayName) return undefined;
  return { id: read.profile.id, name: read.profile.displayName };
}
