# Shelfie

A proof-of-concept site where people lend their tools to, and borrow tools from, other people nearby. It is a demo vehicle for building a software factory, not a hardened product.

## Language

**User**:
A registered person. One User can be an Owner of some Tools and a Borrower of others.
_Avoid_: Lender, member, account, customer

**Owner**:
The role a User plays with respect to a Tool they own.
_Avoid_: Lender, lessor

**Borrower**:
The role a User plays when they reserve someone else's Tool.
_Avoid_: Renter, lessee, requester

**Tool**:
A physical item an Owner offers to lend.
_Avoid_: Item, equipment, listing

**Category**:
A fixed grouping a Tool belongs to, used to filter Tools. Initially Power Tools, Garden and Kitchen.
_Avoid_: Type, tag, department

**Photo**:
An image of a Tool that its Owner uploads, as a JPEG, PNG, WebP or AVIF file. A Tool has at most five, and everyone who can see the Tool can see them.
_Avoid_: Picture, image (in code and messages)

**Thumbnail**:
The one Photo of a Tool shown when browsing Tools. A Tool's only Photo is its Thumbnail; when it has more, the Owner picks which one.
_Avoid_: Cover, main image

**Availability Window**:
A range of whole days that an Owner publishes during which a Tool can be reserved.
_Avoid_: Slot, opening, calendar entry

**Reservation**:
A Borrower's request to hold a Tool for a range of whole days inside an Availability Window, which the Owner accepts or declines. Once accepted, the Tool is held for those days and no one else can reserve it.
_Avoid_: Loan, booking, rental

**Message**:
A text note sent between the Owner and the Borrower of an Accepted Reservation, such as to arrange a pickup time.
_Avoid_: Chat, email, notification

**Note**:
One optional line of text a Borrower attaches to a Reservation request, separate from Messages.
_Avoid_: Comment, reason

**Inbox**:
A User's in-app list of things needing attention (new requests, responses, Messages), with an unread count.
_Avoid_: Notifications, alerts

**Residence**:
The home location of a User, which must resolve to a real place. A Tool is located at its Owner's Residence, and changing a Residence moves the User's Tools with it but leaves existing Accepted Reservations valid.
_Avoid_: Address, home base, tool location

**Radius**:
The fixed 50-mile distance between a Borrower's Residence and a Tool's location. Tools outside it are not visible to that Borrower.
_Avoid_: Range, distance limit

**Pending**:
A Reservation the Owner has not yet accepted or declined. Pending Reservations do not hold any days.

**Accepted**:
A Reservation the Owner has agreed to. Its days are held, and any overlapping Pending Reservations are declined.
_Avoid_: Approved, confirmed

**Declined**:
A Reservation the Owner refused, or one that was automatically refused because an overlapping Reservation was Accepted.
_Avoid_: Rejected, denied

**Cancelled**:
An Accepted Reservation ended by either the Owner or the Borrower, allowed up to one day before its first day, or a Pending Reservation withdrawn by its Borrower at any time before the Owner responds. Cancelling frees the days.
_Avoid_: Withdrawn, revoked
